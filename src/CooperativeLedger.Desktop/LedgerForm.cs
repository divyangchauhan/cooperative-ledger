using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using CooperativeLedger.Domain;

namespace CooperativeLedger.Desktop;

// Small modal forms keep validation beside the fields and leave the main ledger visible.
internal sealed class LedgerForm : Window
{
    private readonly StackPanel fields = new();
    private readonly TextBlock error = new() { TextWrapping = TextWrapping.Wrap, Foreground = System.Windows.Media.Brushes.Firebrick, Margin = new(0, 12, 0, 12) };
    public LedgerForm(Window owner, string title, string save, Action submit)
    {
        Owner = owner; Title = title; Width = 460; SizeToContent = SizeToContent.Height; MaxHeight = 740;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; ResizeMode = ResizeMode.NoResize;
        var root = new DockPanel { Margin = new(24) };
        var footer = new StackPanel(); DockPanel.SetDock(footer, Dock.Bottom); root.Children.Add(footer);
        AutomationProperties.SetAutomationId(error, "FormError"); footer.Children.Add(error);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal }; footer.Children.Add(buttons);
        var saveButton = new Button { Content = save, IsDefault = true, Style = (Style)FindResource("Primary") };
        var cancel = new Button { Content = "Cancel", IsCancel = true };
        buttons.Children.Add(saveButton); buttons.Children.Add(cancel);
        saveButton.Click += (_, _) => { try { submit(); DialogResult = true; } catch (Exception e) { error.Text = e.Message; } };
        root.Children.Add(new ScrollViewer { Content = fields, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        Content = root;
    }
    public void Hint(string text) => fields.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new(0, 0, 0, 12) });
    private T Add<T>(string label, T control) where T : Control
    {
        fields.Children.Add(new Label { Content = label, Target = control });
        AutomationProperties.SetName(control, label); fields.Children.Add(control); return control;
    }
    public TextBox Text(string label, string value = "") => Add(label, new TextBox { Text = value, MaxLength = 200 });
    public DatePicker Date(string label, DateOnly? value) => Add(label, new DatePicker { SelectedDate = value?.ToDateTime(TimeOnly.MinValue) });
    public ComboBox Choice<T>(string label, T value) where T : struct, Enum
        => Add(label, new ComboBox { ItemsSource = Enum.GetValues<T>(), SelectedItem = value, Padding = new(6), MinHeight = 34 });
    public static DateOnly Required(DatePicker field) => field.SelectedDate is { } date ? DateOnly.FromDateTime(date) : throw new LedgerException("Choose a valid date.");
    public static decimal Amount(TextBox field) => decimal.TryParse(field.Text, NumberStyles.Number, CultureInfo.GetCultureInfo("en-IN"), out var value)
        ? value : throw new LedgerException("Enter a valid amount in rupees.");
}
