using System.Globalization;
using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using CooperativeLedger.Domain;

namespace CooperativeLedger.Desktop;

// Small modal forms keep validation beside the fields and leave the main ledger visible.
internal sealed class LedgerForm : Window
{
    private readonly StackPanel fields = new();
    private readonly List<Func<bool>> changed = [];
    private bool submitted;
    private Control? firstField;
    private readonly List<DatePicker> dates = [];
    private readonly TextBlock context = new() { TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.Bold, Margin = new(0, 0, 0, 12) };
    private readonly TextBlock summary = new() { TextWrapping = TextWrapping.Wrap, Margin = new(0, 10, 0, 0) };
    private readonly List<(string Label, Control Field)> namedFields = [];
    private readonly TextBlock error = new() { TextWrapping = TextWrapping.Wrap, Foreground = System.Windows.Media.Brushes.Firebrick, Margin = new(0, 12, 0, 12) };
    public LedgerForm(Window owner, string title, string save, Action submit)
    {
        Owner = owner; Title = title; Width = 460; SizeToContent = SizeToContent.Height; MaxHeight = 740;
        Style = (Style)FindResource(typeof(Window));
        error.Visibility = Visibility.Collapsed;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; ResizeMode = ResizeMode.NoResize;
        Language = System.Windows.Markup.XmlLanguage.GetLanguage("en-IN");
        MaxHeight = Math.Min(740, SystemParameters.WorkArea.Height - 40);
        var root = new DockPanel { Margin = new(24) };
        var footer = new StackPanel(); DockPanel.SetDock(footer, Dock.Bottom); root.Children.Add(footer);
        DockPanel.SetDock(context, Dock.Top); root.Children.Add(context);
        footer.Children.Add(summary);
        AutomationProperties.SetAutomationId(error, "FormError"); footer.Children.Add(error);
        AutomationProperties.SetLiveSetting(error, AutomationLiveSetting.Assertive);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal }; footer.Children.Add(buttons);
        var saveButton = new Button { Content = save, IsDefault = true, Style = (Style)FindResource("Primary") };
        var cancel = new Button { Content = "Cancel", IsCancel = true };
        buttons.Children.Add(saveButton); buttons.Children.Add(cancel);
        saveButton.Click += (_, _) =>
        {
            try { foreach (var date in dates) DateInput.Validate(date); submit(); submitted = true; DialogResult = true; }
            catch (Exception e)
            {
                error.Text = e.Message;
                if (e.Message.Contains("Backdated corrections", StringComparison.OrdinalIgnoreCase)
                    || e.Message.Contains("date order", StringComparison.OrdinalIgnoreCase))
                    error.Text += " No entry was saved. If this is the actual receipt date, cancel and keep the original receipt for administrator review. Leave it unposted until a correction route is approved. Do not use a different date to bypass this check.";
                error.Visibility = Visibility.Visible;
                var target = namedFields.Select(item => (Key: item.Label.Replace(" in INR", "").Replace(" INR", "").Replace("Approved ", "").TrimEnd(' ', '%'), item.Field))
                    .OrderByDescending(item => item.Key.Length).FirstOrDefault(item => e.Message.Contains(item.Key, StringComparison.OrdinalIgnoreCase)).Field;
                if (target is not null) { target.BringIntoView(); target.Focus(); if (target is TextBox text) text.SelectAll(); }
            }
        };
        root.Children.Add(new ScrollViewer { Content = fields, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        Content = root;
        Loaded += (_, _) => firstField?.Focus();
    }
    // Opt-in styling for the loan workspace. Existing forms retain their layout.
    public void UseLoanLayout(string heading)
    {
        Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/CooperativeLedger.Desktop;component/LoanWorkspaceStyles.xaml", UriKind.Relative) });
        Width = 560; Background = System.Windows.Media.Brushes.White; FontSize = 14;
        Foreground = (System.Windows.Media.Brush)FindResource("Ink"); FontFamily = new System.Windows.Media.FontFamily("Arial");
        error.Visibility = Visibility.Collapsed;
        var root = (DockPanel)Content;
        var footer = (StackPanel)root.Children[0];
        var buttons = footer.Children.OfType<StackPanel>().Single();
        var save = (Button)buttons.Children[0]; var cancel = (Button)buttons.Children[1];
        buttons.Children.Clear(); buttons.HorizontalAlignment = HorizontalAlignment.Right;
        buttons.Children.Add(cancel); buttons.Children.Add(save); save.Style = (Style)FindResource("Primary");
        var title = new TextBlock { Text = heading, FontFamily = new System.Windows.Media.FontFamily("Georgia"), FontSize = 23, Margin = new(0, 0, 0, 12) };
        DockPanel.SetDock(title, Dock.Top); root.Children.Insert(1, title);
        context.FontWeight = FontWeights.Normal;
        footer.Children.Remove(summary); fields.Children.Add(summary); summary.Visibility = Visibility.Collapsed;
    }
    public ComboBox Selection<T>(string label, IReadOnlyList<T> choices, string displayMember)
    {
        var field = Add(label, new ComboBox { ItemsSource = choices, SelectedIndex = 0, DisplayMemberPath = displayMember, MinHeight = 38, Padding = new(8) });
        firstField ??= field; changed.Add(() => field.SelectedIndex != 0); return field;
    }
    public void Pair(Control first, Control second)
    {
        var firstLabel = fields.Children.OfType<Label>().Single(l => l.Target == first);
        var secondLabel = fields.Children.OfType<Label>().Single(l => l.Target == second);
        var index = Math.Min(fields.Children.IndexOf(firstLabel), fields.Children.IndexOf(secondLabel));
        fields.Children.Remove(firstLabel); fields.Children.Remove(first); fields.Children.Remove(secondLabel); fields.Children.Remove(second);
        var grid = new Grid(); grid.ColumnDefinitions.Add(new()); grid.ColumnDefinitions.Add(new());
        var left = new StackPanel { Margin = new(0, 0, 6, 0) }; var right = new StackPanel { Margin = new(6, 0, 0, 0) };
        left.Children.Add(firstLabel); left.Children.Add(first); right.Children.Add(secondLabel); right.Children.Add(second);
        Grid.SetColumn(right, 1); grid.Children.Add(left); grid.Children.Add(right); fields.Children.Insert(index, grid);
    }
    public void Notice(string text, bool warning = false) => fields.Children.Add(new Border
    {
        Background = (System.Windows.Media.Brush)FindResource(warning ? "WarningPaper" : "Paper"), CornerRadius = new(6), Padding = new(12), Margin = new(0, 12, 0, 12),
        Child = new TextBlock { Text = text, FontSize = 13, TextWrapping = TextWrapping.Wrap, LineHeight = 20, Foreground = (System.Windows.Media.Brush)FindResource(warning ? "WarningInk" : "Ink") }
    });
    public void Hint(string text) => fields.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new(0, 0, 0, 12) });
    public void Context(string text) => context.Text = text;
    public void Summary(Func<string> text)
    {
        if (summary.Parent == fields) { fields.Children.Remove(summary); fields.Children.Add(summary); }
        summary.Visibility = Visibility.Visible;
        summary.Text = text();
        fields.AddHandler(TextBoxBase.TextChangedEvent, new TextChangedEventHandler((_, _) => summary.Text = text()));
        fields.AddHandler(Selector.SelectionChangedEvent, new SelectionChangedEventHandler((_, _) => summary.Text = text()));
        foreach (var date in dates)
        {
            date.SelectedDateChanged += (_, _) => summary.Text = text();
            date.DateValidationError += (_, _) => Dispatcher.BeginInvoke(() => summary.Text = text());
        }
    }
    public PasswordBox Password(string label)
    {
        var field = Add(label, new PasswordBox { MaxLength = 256 }); firstField ??= field;
        changed.Add(() => field.Password.Length != 0); return field;
    }
    private T Add<T>(string label, T control) where T : Control
    {
        fields.Children.Add(new Label { Content = label, Target = control });
        void ClearError() { error.Text = ""; error.Visibility = Visibility.Collapsed; }
        if (control is TextBox text) text.TextChanged += (_, _) => ClearError();
        if (control is ComboBox choice) choice.SelectionChanged += (_, _) => ClearError();
        AutomationProperties.SetName(control, label); namedFields.Add((label, control)); fields.Children.Add(control); return control;
    }
    public CheckBox Confirmation(string label)
    {
        var field = new CheckBox { Content = new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap }, Margin = new(0, 12, 0, 12) };
        AutomationProperties.SetName(field, label); fields.Children.Add(field); return field;
    }
    public TextBox Text(string label, string value = "")
    {
        var field = Add(label, new TextBox { Text = value, MaxLength = 200 }); firstField ??= field;
        changed.Add(() => field.Text != value); return field;
    }
    public DatePicker Date(string label, DateOnly? value)
    {
        var initial = value?.ToDateTime(TimeOnly.MinValue);
        var field = Add(label, new DatePicker { SelectedDate = initial }); firstField ??= field;
        dates.Add(field);
        changed.Add(() => field.SelectedDate != initial); return field;
    }
    public ComboBox Choice<T>(string label, T value) where T : struct, Enum
    {
        var field = Add(label, new ComboBox { ItemsSource = Enum.GetValues<T>(), SelectedItem = value, Padding = new(6), MinHeight = 34 }); firstField ??= field;
        var text = new FrameworkElementFactory(typeof(TextBlock));
        text.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding { Converter = new BusinessLabel() });
        field.ItemTemplate = new DataTemplate { VisualTree = text };
        changed.Add(() => !Equals(field.SelectedItem, value)); return field;
    }
    protected override void OnClosing(CancelEventArgs e)
    {
        if (!submitted && changed.Any(test => test()) && MessageBox.Show(this, "Discard the changes in this form? Choose No to continue editing.", "Unsaved changes", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
            e.Cancel = true;
        base.OnClosing(e);
    }
    public static DateOnly Required(DatePicker field) => DateInput.Optional(field) ?? throw new LedgerException($"Choose a valid date for {AutomationProperties.GetName(field).ToLowerInvariant()}.");
    public static decimal Amount(TextBox field) => decimal.TryParse(field.Text, NumberStyles.Number, CultureInfo.GetCultureInfo("en-IN"), out var value)
        ? value : throw new LedgerException("Enter a valid amount in rupees.");
}
