using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using CooperativeLedger.Infrastructure;
using Microsoft.Win32;

namespace CooperativeLedger.Desktop;

public sealed class LedgerLocationWindow : Window
{
    private readonly LedgerLocation locations;
    private readonly TextBox path = new();
    private readonly TextBlock message = new();
    private readonly TextBlock explanation = new();
    private readonly Button proceed = new() { Content = "Continue", IsDefault = true, IsEnabled = false };
    private string mode = "";
    public LedgerFolder? SelectedFolder { get; private set; }

    public LedgerLocationWindow(LedgerLocation locations, string? remembered, string? error)
    {
        this.locations = locations;
        Title = "Choose ledger location";
        Width = 700; Height = 640; MinWidth = 540; MinHeight = 480;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Style = (Style)FindResource(typeof(Window));
        var root = new DockPanel { Margin = new Thickness(28) };
        var footer = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        var privacy = new Button { Content = "About and privacy" };
        privacy.Click += (_, _) => new AboutWindow { Owner = this }.ShowDialog();
        var cancel = new Button { Content = "Cancel", IsCancel = true };
        proceed.Style = (Style)FindResource("Primary");
        proceed.Click += Continue;
        footer.Children.Add(privacy); footer.Children.Add(cancel); footer.Children.Add(proceed);
        DockPanel.SetDock(footer, Dock.Bottom); root.Children.Add(footer);
        var body = new StackPanel();
        body.Children.Add(new TextBlock { Text = "Choose your ledger folder", Style = (Style)FindResource("Heading") });
        body.Children.Add(new TextBlock { Text = "Keep society records in a folder you control. Uninstalling the app leaves this folder in place.", Style = (Style)FindResource("Hint") });
        if (!string.IsNullOrEmpty(error)) body.Children.Add(new TextBlock { Text = error, Margin = new Thickness(0, 0, 0, 16), FontWeight = FontWeights.Bold });
        if (!string.IsNullOrEmpty(remembered)) body.Children.Add(new TextBlock { Text = "Last ledger folder: " + remembered, Margin = new Thickness(0, 0, 0, 16) });
        AddChoice(body, "Create a ledger", "create", "Choose an empty folder for a new society ledger.");
        AddChoice(body, "Open an existing ledger", "open", "Choose the folder containing ledger.sqlite. Existing records and accounts will be used.");
        if (locations.HasPreviousLedger)
        {
            AddChoice(body, "Copy previous ledger", "copy", "Choose an empty destination folder. The previous ledger will be copied, and the original will stay at " + locations.PreviousDirectory + ". Close the old app first. Use the new copy from then on; the two copies do not synchronize.");
        }
        explanation.Margin = new Thickness(0, 12, 0, 8); body.Children.Add(explanation);
        body.Children.Add(new Label { Content = "Ledger folder", Target = path });
        AutomationProperties.SetAutomationId(path, "LedgerFolderInput"); AutomationProperties.SetName(path, "Ledger folder");
        body.Children.Add(path);
        var browse = new Button { Content = "Browse folders", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 12) };
        browse.Click += (_, _) =>
        {
            var dialog = new OpenFolderDialog { Title = "Choose ledger folder", Multiselect = false };
            if (Directory.Exists(path.Text)) dialog.InitialDirectory = path.Text;
            if (dialog.ShowDialog(this) == true) path.Text = dialog.FolderName;
        };
        body.Children.Add(browse);
        body.Children.Add(new TextBlock { Text = "Use a local fixed drive. Keep the active ledger out of AppData, OneDrive, other sync folders and network shares. Store backup copies separately.", Style = (Style)FindResource("Hint") });
        message.Foreground = (Brush)FindResource("Ink");
        AutomationProperties.SetAutomationId(message, "LocationError"); AutomationProperties.SetLiveSetting(message, AutomationLiveSetting.Assertive);
        body.Children.Add(message);
        root.Children.Add(new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        Content = root;
    }

    private void AddChoice(Panel panel, string title, string value, string detail)
    {
        var radio = new RadioButton { Content = title, GroupName = "LedgerAction", Margin = new Thickness(0, 6, 0, 6), Padding = new Thickness(4), FontSize = 16 };
        radio.Checked += (_, _) => { mode = value; explanation.Text = detail; message.Text = ""; proceed.IsEnabled = true; };
        panel.Children.Add(radio);
    }

    private void Continue(object sender, RoutedEventArgs e)
    {
        try
        {
            SelectedFolder = mode switch
            {
                "create" => locations.Create(path.Text),
                "open" => locations.Open(path.Text),
                "copy" => locations.CopyPrevious(path.Text),
                _ => throw new InvalidOperationException("Choose whether to create, open or copy a ledger.")
            };
            DialogResult = true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or CooperativeLedger.Domain.LedgerException or Microsoft.Data.Sqlite.SqliteException)
        { message.Text = error.Message; message.BringIntoView(); }
    }
}
