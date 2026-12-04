using System.Windows;
using System.Windows.Controls;

namespace CooperativeLedger.Desktop;

public sealed class ChangePasswordWindow : Window
{
    private readonly PasswordBox current = new();
    private readonly PasswordBox next = new();
    private readonly PasswordBox confirm = new();
    public string CurrentPassword { get; private set; } = "";
    public string NewPassword { get; private set; } = "";
    public ChangePasswordWindow(Action<string, string> change)
    {
        Title = "Change my password"; Width = 440; SizeToContent = SizeToContent.Height;
        Style = (Style)FindResource(typeof(Window));
        ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(24) };
        foreach (var (label, field) in new[] { ("Current password", current), ("New password", next), ("Confirm new password", confirm) })
        {
            field.MaxLength = 256;
            System.Windows.Automation.AutomationProperties.SetName(field, label);
            panel.Children.Add(new Label { Content = label, Target = field }); panel.Children.Add(field);
        }
        var error = new TextBlock { Margin = new Thickness(0,12,0,12), Text = "Use at least 8 characters. You will sign in again afterwards." };
        panel.Children.Add(error);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        var save = new Button { Content = "Change password", IsDefault = true };
        save.Click += (_, _) =>
        {
            if (next.Password != confirm.Password) { error.Text = "The new passwords do not match."; return; }
            try
            {
                change(current.Password, next.Password);
                CurrentPassword = current.Password; NewPassword = next.Password; DialogResult = true;
            }
            catch (Exception exception) { error.Text = exception.Message; current.Focus(); }
        };
        buttons.Children.Add(save); buttons.Children.Add(new Button { Content = "Cancel", IsCancel = true });
        panel.Children.Add(buttons); Content = panel;
        Loaded += (_, _) => current.Focus();
    }
}
