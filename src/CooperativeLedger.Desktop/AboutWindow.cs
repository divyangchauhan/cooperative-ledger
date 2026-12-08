using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace CooperativeLedger.Desktop;

public sealed class AboutWindow : Window
{
    public AboutWindow()
    {
        Title = "About and privacy";
        Width = 640; Height = 620; MinWidth = 480; MinHeight = 400;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Style = (Style)FindResource(typeof(Window));
        var panel = new DockPanel { Margin = new Thickness(24) };
        var close = new Button { Content = "Close", IsCancel = true, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        close.Click += (_, _) => Close();
        DockPanel.SetDock(close, Dock.Bottom); panel.Children.Add(close);
        var version = Assembly.GetExecutingAssembly().GetName().Version!;
        var heading = new TextBlock { Text = $"Cooperative Ledger {version.Major}.{version.Minor}.{version.Build}", FontSize = 24, Margin = new Thickness(0, 0, 0, 16) };
        DockPanel.SetDock(heading, Dock.Top); panel.Children.Add(heading);
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("CooperativeLedger.Privacy.txt")!;
        using var reader = new StreamReader(stream);
        var text = new TextBox { Text = reader.ReadToEnd(), IsReadOnly = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        AutomationProperties.SetName(text, "Privacy policy and support");
        panel.Children.Add(text);
        Content = panel;
    }
}
