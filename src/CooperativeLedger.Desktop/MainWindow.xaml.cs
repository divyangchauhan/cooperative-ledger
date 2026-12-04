using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using CooperativeLedger.Application;
using CooperativeLedger.Domain;
using Microsoft.Win32;

namespace CooperativeLedger.Desktop;

public partial class MainWindow : Window
{
    private readonly LedgerApplication ledger;
    private Guid session;
    private Member? editing;
    private DateTime blankJoiningDate = DateTime.Today;
    private bool busy;

    public MainWindow(LedgerApplication ledger, string dataDirectory)
    {
        this.ledger = ledger;
        InitializeComponent();
        DataFolderText.Text = dataDirectory;
        ShowAccess();
    }

    private void ShowAccess()
    {
        session = Guid.Empty;
        Workspace.Visibility = Visibility.Collapsed;
        AccessPanel.Visibility = Visibility.Visible;
        SignOutButton.Visibility = Visibility.Collapsed;
        IdentityText.Text = "Works offline";
        SocietyHeading.Text = ledger.SocietyName;
        var setup = !ledger.IsInitialized;
        SocietySetupPanel.Visibility = ConfirmSetupPanel.Visibility = setup ? Visibility.Visible : Visibility.Collapsed;
        AccessHeading.Text = setup ? "Set up your society" : "Welcome back";
        AccessHint.Text = setup ? "Create the administrator account. You can add a staff account after setup. Use a password with at least 8 characters." : "Sign in with your local staff or administrator account.";
        AccessButton.Content = setup ? "Create administrator" : "Sign in";
        PasswordInput.Clear(); ConfirmPasswordInput.Clear();
        StaffPasswordInput.Clear(); StaffConfirmInput.Clear();
        MembersGrid.ItemsSource = null; StaffGrid.ItemsSource = null;
        DuesHost.Content = null;
        LoanHost.Content = null;
        editing = null; MemberIdInput.Clear(); MemberNameInput.Clear();
        UsernameInput.Focus();
    }

    private async void Access_Click(object sender, RoutedEventArgs e)
    {
        var setup = !ledger.IsInitialized;
        var name = SocietyInput.Text; var username = UsernameInput.Text; var password = PasswordInput.Password; var confirmation = ConfirmPasswordInput.Password;
        await Run(async () =>
        {
            if (setup && password != confirmation) throw new LedgerException("The passwords do not match.");
            session = await Task.Run(() => { if (setup) ledger.Setup(name, username, password); return ledger.SignIn(username, password); });
            PasswordInput.Clear(); ConfirmPasswordInput.Clear();
            var account = ledger.CurrentAccount(session);
            DuesHost.Content = new DuesView(ledger, session);
            LoanHost.Content = new LoanView(ledger, session);
            SocietyHeading.Text = ledger.SocietyName;
            IdentityText.Text = $"{account.Username} · {account.Role}";
            AccessPanel.Visibility = Visibility.Collapsed;
            Workspace.Visibility = SignOutButton.Visibility = Visibility.Visible;
            AdminAccountsPanel.Visibility = RestorePanel.Visibility = account.Role == StaffRole.Administrator ? Visibility.Visible : Visibility.Collapsed;
            Workspace.SelectedIndex = 0;
            if (account.Role == StaffRole.Administrator) StaffGrid.ItemsSource = ledger.GetStaff(session);
            SearchInput.Clear(); RefreshMembers(); ClearEditor(); RefreshBackup();
        }, setup ? "Society created. Add a staff account under Accounts for daily work." : "Signed in.");
    }

    private void RefreshMembers()
    {
        var members = ledger.SearchMembers(session, SearchInput.Text);
        MembersGrid.ItemsSource = members;
        MemberCount.Text = $"{members.Count} member{(members.Count == 1 ? "" : "s")}";
    }
    private async void Search_Click(object sender, RoutedEventArgs e) => await Run(() => { RefreshMembers(); return Task.CompletedTask; }, "Register refreshed.");
    private void Search_KeyDown(object sender, KeyEventArgs e) { if (e.Key == Key.Enter) { e.Handled = true; Search_Click(sender, e); } }
    private bool HasDraft() => session != Guid.Empty && (MemberIdInput.Text != (editing?.MemberId ?? "")
        || MemberNameInput.Text != (editing?.FullName ?? "") || JoiningDateInput.SelectedDate != (editing?.JoiningDate.ToDateTime(TimeOnly.MinValue) ?? blankJoiningDate));
    private bool CanDiscard() => !HasDraft() || MessageBox.Show(this, "Discard the unsaved member changes?", "Unsaved member", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
    private void ClearEditor()
    {
        editing = null; MemberIdInput.Clear(); MemberNameInput.Clear(); blankJoiningDate = DateTime.Today;
        JoiningDateInput.SelectedDate = blankJoiningDate; EditorHeading.Text = "New member";
    }
    private void NewMember_Click(object sender, RoutedEventArgs e) { if (CanDiscard()) { ClearEditor(); MemberIdInput.Focus(); } }
    private void CancelMember_Click(object sender, RoutedEventArgs e) { if (CanDiscard()) ClearEditor(); }
    private void EditMember_Click(object sender, RoutedEventArgs e)
    {
        if (MembersGrid.SelectedItem is not Member member) { SetStatus("Select a member to edit.", true); return; }
        if (!CanDiscard()) return;
        editing = member; MemberIdInput.Text = member.MemberId; MemberNameInput.Text = member.FullName;
        JoiningDateInput.SelectedDate = member.JoiningDate.ToDateTime(TimeOnly.MinValue); EditorHeading.Text = "Edit member";
    }
    private void Member_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject source && ItemsControl.ContainerFromElement(MembersGrid, source) is DataGridRow { Item: Member })
        { e.Handled = true; OpenMemberDetails(); }
    }
    private void Member_KeyDown(object sender, KeyEventArgs e)
    { if (e.Key == Key.Enter) { e.Handled = true; OpenMemberDetails(); } }
    private void MemberDetails_Click(object sender, RoutedEventArgs e) => OpenMemberDetails();
    private void OpenMemberDetails()
    {
        if (MembersGrid.SelectedItem is not Member member) { SetStatus("Select a member to view.", true); return; }
        var window = new MemberDetailsWindow(ledger, session, member.Id) { Owner = this };
        window.ShowDialog();
        if (window.OpenDuesRequested)
        {
            Workspace.SelectedIndex = 3;
            ((DuesView)DuesHost.Content).ShowMember(member.Id, window.BalanceDate, window.SelectedDuesPeriod);
        }
    }
    private async void SaveMember_Click(object sender, RoutedEventArgs e)
    {
        var id = MemberIdInput.Text; var name = MemberNameInput.Text; var date = JoiningDateInput.SelectedDate; var previous = editing;
        await Run(async () =>
        {
            if (date is null) throw new LedgerException("Choose a valid joining date.");
            await Task.Run(() => ledger.SaveMember(session, previous?.Id, id, name, DateOnly.FromDateTime(date.Value), previous?.Revision ?? 0));
            SearchInput.Clear(); RefreshMembers(); ClearEditor();
        }, "Member saved.");
    }
    private void SignOut_Click(object sender, RoutedEventArgs e)
    {
        if (!CanDiscard()) return;
        ledger.SignOut(session); ShowAccess(); SetStatus("Signed out.");
    }
    private void RefreshBackup()
    {
        var backup = ledger.LastBackup(session);
        BackupStatus.Text = backup is null ? "No backup saved yet." : $"Last backup: {backup.CreatedAt.ToLocalTime():dd MMM yyyy, HH:mm}\n{backup.Path}";
    }
    private async void Backup_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { Title = "Save a complete backup", Filter = "Ledger backup (*.sqlite)|*.sqlite", FileName = $"cooperative-backup-{DateTime.Now:yyyyMMdd-HHmmss}.sqlite", OverwritePrompt = false };
        if (dialog.ShowDialog(this) != true) return;
        await Run(async () => { await Task.Run(() => ledger.Backup(session, dialog.FileName)); RefreshBackup(); }, "Backup saved to " + dialog.FileName);
    }
    private async void Export_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { Title = "Export all to Excel", Filter = "Excel workbook (*.xlsx)|*.xlsx", FileName = $"cooperative-export-{DateTime.Now:yyyyMMdd-HHmmss}.xlsx", OverwritePrompt = false };
        if (dialog.ShowDialog(this) != true) return;
        await Run(() => Task.Run(() => ledger.ExportExcel(session, dialog.FileName)), "Excel export saved to " + dialog.FileName);
    }
    private async void Restore_Click(object sender, RoutedEventArgs e)
    {
        if (!CanDiscard()) return;
        var dialog = new OpenFileDialog { Title = "Choose a complete backup", Filter = "Ledger backup (*.sqlite)|*.sqlite|All files (*.*)|*.*" };
        if (dialog.ShowDialog(this) != true) return;
        if (MessageBox.Show(this, "Replace the current ledger with this backup?\n\n" + dialog.FileName + "\n\nThe current database will be kept as a safety copy. Sign in with an account from the backup afterwards.", "Restore backup", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        await Run(async () =>
        {
            var result = await Task.Run(() => ledger.Restore(session, dialog.FileName));
            ShowAccess();
            MessageBox.Show(this, "Backup restored. The previous database is saved at:\n\n" + result.PreviousDatabasePath, "Restore complete");
        }, "Backup restored. Sign in using an account from that backup.");
    }
    private string StaffPassword()
    {
        if (StaffPasswordInput.Password != StaffConfirmInput.Password) throw new LedgerException("The new passwords do not match.");
        return StaffPasswordInput.Password;
    }
    private async void CreateStaff_Click(object sender, RoutedEventArgs e)
    {
        await Run(async () =>
        {
            var username = StaffUsernameInput.Text; var password = StaffPassword();
            await Task.Run(() => ledger.CreateStaff(session, username, password));
            StaffUsernameInput.Clear(); StaffPasswordInput.Clear(); StaffConfirmInput.Clear(); StaffGrid.ItemsSource = ledger.GetStaff(session);
        }, "Staff account created.");
    }
    private async void ResetStaff_Click(object sender, RoutedEventArgs e)
    {
        await Run(async () =>
        {
            if (StaffGrid.SelectedItem is not StaffAccount account) throw new LedgerException("Select the staff account whose password needs resetting.");
            var password = StaffPassword();
            await Task.Run(() => ledger.ResetStaffPassword(session, account.Id, password));
            StaffPasswordInput.Clear(); StaffConfirmInput.Clear();
        }, "Staff password reset.");
    }
    private async void ChangePassword_Click(object sender, RoutedEventArgs e)
    {
        if (!CanDiscard()) return;
        var dialog = new ChangePasswordWindow { Owner = this };
        if (dialog.ShowDialog() != true) return;
        await Run(async () => { await Task.Run(() => ledger.ChangePassword(session, dialog.CurrentPassword, dialog.NewPassword)); ShowAccess(); }, "Password changed. Sign in with your new password.");
    }
    private async Task Run(Func<Task> work, string success)
    {
        if (busy) return;
        busy = true; ContentRoot.IsEnabled = false; SignOutButton.IsEnabled = false; SetStatus("Working...");
        try { await work(); SetStatus(success); }
        catch (Exception error) { SetStatus(error is LedgerException ? error.Message : "The operation could not finish. " + error.Message, true); }
        finally { busy = false; ContentRoot.IsEnabled = true; SignOutButton.IsEnabled = true; }
    }
    private void SetStatus(string message, bool error = false)
    {
        StatusText.Text = message; StatusText.Foreground = error ? Brushes.Firebrick : (Brush)FindResource("Ink");
    }
    protected override void OnClosing(CancelEventArgs e)
    {
        if (busy) { e.Cancel = true; SetStatus("Wait for the current operation to finish before closing."); }
        else if (!CanDiscard()) e.Cancel = true;
        base.OnClosing(e);
    }
}
