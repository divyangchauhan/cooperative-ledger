using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using CooperativeLedger.Domain;

namespace CooperativeLedger.Desktop;

// WPF otherwise replaces an invalid typed date with the previous selected date.
public static class DateInput
{
    public static readonly DependencyProperty EnabledProperty = DependencyProperty.RegisterAttached("Enabled", typeof(bool), typeof(DateInput), new PropertyMetadata(false, Enable));
    private static readonly DependencyProperty InvalidTextProperty = DependencyProperty.RegisterAttached("InvalidText", typeof(string), typeof(DateInput));
    public static bool GetEnabled(DependencyObject value) => (bool)value.GetValue(EnabledProperty);
    public static void SetEnabled(DependencyObject value, bool enabled) => value.SetValue(EnabledProperty, enabled);
    private static void Enable(DependencyObject value, DependencyPropertyChangedEventArgs args)
    {
        if (value is not DatePicker field || args.NewValue is not true) return;
        field.DateValidationError += (_, error) =>
        {
            field.SetValue(InvalidTextProperty, error.Text);
            field.SetCurrentValue(Control.BorderBrushProperty, Brushes.Firebrick);
            AutomationProperties.SetHelpText(field, "Invalid date. Enter a real date, for example 28 Feb 2026.");
            field.Dispatcher.BeginInvoke(() =>
            {
                if (field.GetValue(InvalidTextProperty) is string invalid && field.Template.FindName("PART_TextBox", field) is DatePickerTextBox text)
                    text.Text = invalid;
            });
        };
        field.PreviewTextInput += (_, _) => Clear(field);
        field.PreviewKeyDown += (_, key) => { if (key.Key is Key.Back or Key.Delete) Clear(field); };
        field.SelectedDateChanged += (_, _) => Clear(field);
    }
    private static void Clear(DatePicker field)
    {
        field.ClearValue(InvalidTextProperty); field.ClearValue(Control.BorderBrushProperty);
        AutomationProperties.SetHelpText(field, "Enter day, month and year, for example 28 Feb 2026.");
    }
    public static void Validate(DatePicker field)
    {
        if (field.GetValue(InvalidTextProperty) is string invalid)
        {
            field.Focus();
            throw new LedgerException($"{AutomationProperties.GetName(field)}: '{invalid}' is not a valid date. Enter a real date, for example 28 Feb 2026.");
        }
    }
    public static DateOnly? Optional(DatePicker field)
    {
        Validate(field); return field.SelectedDate is {} date ? DateOnly.FromDateTime(date) : null;
    }
    public static string Review(DatePicker field) => field.GetValue(InvalidTextProperty) is string
        ? "invalid date" : field.SelectedDate?.ToString("dd MMM yyyy") ?? "not recorded";
}
