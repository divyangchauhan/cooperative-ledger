using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CooperativeLedger.BackgroundHost;

internal static class Program
{
    private sealed record Request(long Handle = 0, string Path = "", string Kind = "capture", string Window = "", string Target = "", string Value = "", bool ById = false);
    private static IEnumerable<DependencyObject> Children(DependencyObject root)
    {
        yield return root;
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            foreach (var child in Children(VisualTreeHelper.GetChild(root, i))) yield return child;
    }
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] private static extern IntPtr GetThreadDesktop(uint thread);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] private static extern bool GetUserObjectInformation(IntPtr handle, int index, StringBuilder text, int length, out int needed);

    [STAThread]
    private static int Main(string[] args)
    {
        var desktop = new StringBuilder(256);
        if (Environment.GetEnvironmentVariable("LEDGER_BACKGROUND_REVIEW") != "1"
            || !GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()), 2, desktop, 512, out _)
            || !desktop.ToString().StartsWith("LedgerReview_", StringComparison.Ordinal)
            || args.Length != 2 || args[0] != "--data-dir") return 2;
        var outputRoot = Path.GetDirectoryName(Path.GetFullPath(args[1]))! + Path.DirectorySeparatorChar;
        RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
        // Run the actual application bootstrap, windows and operations.
        // Capture and scoped control driving live only in this test host.
        var app = new CooperativeLedger.Desktop.App();
        app.InitializeComponent();
        _ = Task.Run(async () =>
        {
            while (!app.Dispatcher.HasShutdownStarted)
            {
                using var pipe = new NamedPipeServerStream("ledger-review-capture-" + Environment.ProcessId, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                await pipe.WaitForConnectionAsync();
                using var reader = new StreamReader(pipe, leaveOpen: true);
                using var writer = new StreamWriter(pipe, leaveOpen: true) { AutoFlush = true };
                try
                {
                    var request = JsonSerializer.Deserialize<Request>((await reader.ReadLineAsync())!)!;
                    if (request.Kind != "capture")
                    {
                        var answer = await app.Dispatcher.InvokeAsync(() =>
                        {
                            var window = app.Windows.Cast<Window>().LastOrDefault(w => w.IsVisible && w.Title == request.Window);
                            if (window is null) return "native";
                            window.UpdateLayout();
                            var controls = Children(window).OfType<FrameworkElement>().Where(e => e.IsVisible).ToArray();
                            bool Matches(FrameworkElement e) => request.ById ? e.Name == request.Target : AutomationProperties.GetName(e) == request.Target;
                            if (request.Kind == "invoke")
                            {
                                var button = controls.OfType<Button>().First(b => Matches(b) || b.Content as string == request.Target);
                                if (!button.IsEnabled) throw new InvalidOperationException("Button is disabled: " + request.Target);
                                // Invoke WPF's normal button path, including commands and IsCancel.
                                // Raising Click alone skips those behaviors and can leave dialogs open.
                                app.Dispatcher.BeginInvoke(() => typeof(Button).GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(button, null));
                            }
                            else if (request.Kind == "tab") controls.OfType<TabItem>().First(t => t.Header as string == request.Target).IsSelected = true;
                            else if (request.Kind == "choice") controls.OfType<ComboBox>().First(Matches).SelectedIndex = int.Parse(request.Value);
                            else
                            {
                                var field = controls.First(e => Matches(e) && e is TextBox or PasswordBox or DatePicker);
                                if (field is TextBox text) text.Text = request.Value;
                                else if (field is PasswordBox password) password.Password = request.Value;
                                else if (field is DatePicker date) date.Text = request.Value;
                            }
                            window.UpdateLayout(); return "done";
                        });
                        await writer.WriteLineAsync(answer); continue;
                    }
                    var path = Path.GetFullPath(request.Path);
                    if (!path.StartsWith(outputRoot, StringComparison.OrdinalIgnoreCase) || Path.GetExtension(path) != ".png") throw new InvalidOperationException("Capture path must be inside this synthetic run.");
                    var result = await app.Dispatcher.InvokeAsync(() =>
                    {
                        var window = app.Windows.Cast<Window>().SingleOrDefault(w => new WindowInteropHelper(w).Handle.ToInt64() == request.Handle);
                        if (window is null) return "native";
                        window.UpdateLayout();
                        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(window.ActualWidth), (int)Math.Ceiling(window.ActualHeight), 96, 96, PixelFormats.Pbgra32);
                        bitmap.Render(window);
                        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
                        using var output = File.Create(path); encoder.Save(output);
                        return "rendered";
                    }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                    await writer.WriteLineAsync(result);
                }
                catch (Exception error) { await writer.WriteLineAsync("error: " + error.Message); }
            }
        });
        return app.Run();
    }
}
