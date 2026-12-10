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
    private readonly Action? chooseLedger;
    private readonly Dictionary<Guid, DateOnly> memberDates = [];

    private void About_Click(object sender, RoutedEventArgs e) => new AboutWindow { Owner = this }.ShowDialog();
    private void ChooseLedger_Click(object sender, RoutedEventArgs e)
    {
        if (!busy && session == Guid.Empty) chooseLedger?.Invoke();
    }

    public MainWindow(LedgerApplication ledger, string dataDirectory, Action? chooseLedger = null)
    {
        this.ledger = ledger;
        this.chooseLedger = chooseLedger;
        InitializeComponent();
        DataFolderText.Text = dataDirectory;
        ShowAccess();
    }

    private void ShowAccess()
    {
        session = Guid.Empty;
        ChooseLedgerButton.Visibility = chooseLedger is null ? Visibility.Collapsed : Visibility.Visible;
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
        SavingsHost.Content = null;
        editing = null; MemberIdInput.Clear(); MemberNameInput.Clear();
        memberDates.Clear();
        AccessHint.Text += setup ? "" : " Forgotten your staff password? Ask the administrator to reset it under Accounts. There is no email recovery. Administrator passwords cannot be reset here. Contact the person who keeps the society's administrator credentials.";
        Dispatcher.BeginInvoke(() => { if (setup) SocietyInput.Focus(); else UsernameInput.Focus(); });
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
            SavingsHost.Content = new SavingsView(ledger, session);
            SocietyHeading.Text = ledger.SocietyName;
            IdentityText.Text = $"{account.Username} · {account.Role}";
            AccessPanel.Visibility = Visibility.Collapsed;
            ChooseLedgerButton.Visibility = Visibility.Collapsed;
            Workspace.Visibility = SignOutButton.Visibility = Visibility.Visible;
            AdminAccountsPanel.Visibility = RestorePanel.Visibility = ExcelImportPanel.Visibility = account.Role == StaffRole.Administrator ? Visibility.Visible : Visibility.Collapsed;
            RestoreRestriction.Visibility = account.Role == StaffRole.Administrator ? Visibility.Collapsed : Visibility.Visible;
            Workspace.SelectedIndex = 0;
            if (account.Role == StaffRole.Administrator) StaffGrid.ItemsSource = ledger.GetStaff(session);
            SearchInput.Clear(); RefreshMembers(); ClearEditor(); RefreshBackup();
        }, setup ? "Society created. Add a staff account under Accounts for daily work." : "Signed in.");
    }

    private void RefreshMembers()
    {
        var selected = (MembersGrid.SelectedItem as Member)?.Id;
        var members = ledger.SearchMembers(session, SearchInput.Text);
        MembersGrid.ItemsSource = members;
        MembersGrid.SelectedItem = members.FirstOrDefault(m => m.Id == selected);
        MemberCount.Text = $"{members.Count} member{(members.Count == 1 ? "" : "s")}";
        MemberGuidance.Text = members.Count == 0
            ? string.IsNullOrWhiteSpace(SearchInput.Text) ? "No members yet. Enter Member ID, full name and joining date, then Save member." : "No matching members. Change the Member ID or name, or clear the search."
            : "Select a member and View details for dues and loans. Double-click or Enter also opens details.";
    }
    private async void Search_Click(object sender, RoutedEventArgs e) => await Run(() => { RefreshMembers(); return Task.CompletedTask; }, "Register refreshed.");
    private void Search_KeyDown(object sender, KeyEventArgs e) { if (e.Key == Key.Enter) { e.Handled = true; Search_Click(sender, e); } }
    private bool HasDraft() => session != Guid.Empty && (MemberIdInput.Text != (editing?.MemberId ?? "")
        || MemberNameInput.Text != (editing?.FullName ?? "") || JoiningDateInput.SelectedDate != (editing?.JoiningDate.ToDateTime(TimeOnly.MinValue) ?? blankJoiningDate));
    private bool CanDiscard() => !HasDraft() || MessageBox.Show(this, "Discard the unsaved member changes?", "Unsaved member", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
    private void ClearEditor()
    {
        MemberError.Text = "";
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
    {
        if (e.Key is Key.Down or Key.Home && MembersGrid.SelectedItem is null && MembersGrid.Items.Count > 0)
        { MembersGrid.SelectedIndex = 0; MembersGrid.ScrollIntoView(MembersGrid.SelectedItem); e.Handled = true; }
        if (e.Key == Key.Enter) { e.Handled = true; OpenMemberDetails(); }
    }
    private void MemberDetails_Click(object sender, RoutedEventArgs e) => OpenMemberDetails();
    private void OpenMemberDetails()
    {
        if (MembersGrid.SelectedItem is not Member member) { SetStatus("Select a member to view.", true); return; }
        var window = new MemberDetailsWindow(ledger, session, member.Id, memberDates.GetValueOrDefault(member.Id, DateOnly.FromDateTime(DateTime.Today))) { Owner = this };
        window.ShowDialog();
        memberDates[member.Id] = window.LastViewedDate;
        if (window.OpenSavingsRequested)
        {
            Workspace.SelectedIndex = 5;
            ((SavingsView)SavingsHost.Content).ShowMember(member.Id, window.BalanceDate);
        }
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
            DateInput.Validate(JoiningDateInput);
            var saved = await Task.Run(() => ledger.SaveMember(session, previous?.Id, id, name, DateOnly.FromDateTime(date.Value), previous?.Revision ?? 0));
            RefreshMembers();
            if (!MembersGrid.Items.Cast<Member>().Any(m => m.Id == saved.Id)) { SearchInput.Clear(); RefreshMembers(); }
            MembersGrid.SelectedItem = MembersGrid.Items.Cast<Member>().Single(m => m.Id == saved.Id);
            MembersGrid.ScrollIntoView(MembersGrid.SelectedItem); ClearEditor();
        }, $"Member saved: {id} · {name}. The member is selected for View details.");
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
        if (!ChooseDestination(dialog)) return;
        await Run(async () => { await Task.Run(() => ledger.Backup(session, dialog.FileName)); RefreshBackup(); }, "Backup saved to " + dialog.FileName);
    }
    private async void Export_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { Title = "Export all to Excel", Filter = "Excel workbook (*.xlsx)|*.xlsx", FileName = $"cooperative-export-{DateTime.Now:yyyyMMdd-HHmmss}.xlsx", OverwritePrompt = false };
        if (!ChooseDestination(dialog)) return;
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
        }, "Backup restored. Sign in using an account from that backup.", "Restore could not finish. If the backup was rejected, the current ledger is unchanged. Choose another valid backup. ");
    }
    private async void ExcelTemplate_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { Title = "Save Excel import template", Filter = "Excel workbook (*.xlsx)|*.xlsx", FileName = "cooperative-import-template.xlsx", OverwritePrompt = false };
        if (!ChooseDestination(dialog)) return;
        await Run(() => Task.Run(() => ledger.SaveExcelTemplate(session, dialog.FileName)), "Excel import template saved to " + dialog.FileName);
    }
    private async void ExcelImport_Click(object sender, RoutedEventArgs e)
    {
        if (!CanDiscard()) return;
        var dialog = new OpenFileDialog { Title = "Choose Excel workbook to import", Filter = "Excel workbook (*.xlsx)|*.xlsx" };
        if (dialog.ShowDialog(this) != true) return;
        ExcelImportPreview? preview = null;
        await Run(async () => preview = await Task.Run(() => ledger.PreviewExcelImport(session, dialog.FileName)), "Excel workbook checked. Review the preview before importing.");
        if (preview is null) return;
        var window = new ExcelImportWindow(ledger, session, preview) { Owner = this };
        try
        {
            if (window.ShowDialog() != true) { SetStatus("Excel import cancelled. No records were changed."); return; }
            FinishExcelImport(window.Receipt!);
        }
        finally { ledger.CancelExcelImport(session, preview.Id); }
    }
    private async void SimpleExcelTemplate_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { Title = "Save simplified Excel template", Filter = "Excel workbook (*.xlsx)|*.xlsx", FileName = "cooperative-simple-import.xlsx", OverwritePrompt = false };
        if (!ChooseDestination(dialog)) return;
        await Run(() => Task.Run(() => ledger.SaveSimpleExcelTemplate(session, dialog.FileName)), "Simplified Excel template saved to " + dialog.FileName);
    }
    private async void SimpleExcelImport_Click(object sender, RoutedEventArgs e)
    {
        if (!CanDiscard()) return;
        var dialog = new OpenFileDialog { Title = "Choose simplified Excel workbook", Filter = "Excel workbook (*.xlsx)|*.xlsx" };
        if (dialog.ShowDialog(this) != true) return;
        SimpleImportSetup? setup = null;
        await Run(async () => setup = await Task.Run(() => ledger.PrepareSimpleExcelImport(session, dialog.FileName)), "Simplified workbook checked. Complete the import setup and review the calculated balances.");
        if (setup is null) return;
        try
        {
            var window = new SimpleImportSetupWindow(ledger, session, setup) { Owner = this };
            if (window.ShowDialog() == true) FinishExcelImport(window.Receipt!);
            else SetStatus("Simplified import cancelled. No records were changed.");
        }
        finally { ledger.CancelSimpleExcelImport(session, setup.Id); }
    }
    private void FinishExcelImport(ExcelImportReceipt receipt)
    {
        SearchInput.Clear(); RefreshMembers(); ClearEditor();
        DuesHost.Content = new DuesView(ledger, session);
        LoanHost.Content = new LoanView(ledger, session);
        SavingsHost.Content = new SavingsView(ledger, session);
        SetStatus($"Imported {receipt.Added} records. Safety backup: {receipt.SafetyBackupPath}");
    }
    private bool ChooseDestination(SaveFileDialog dialog)
    {
        while (dialog.ShowDialog(this) == true)
        {
            if (!File.Exists(dialog.FileName) && !Directory.Exists(dialog.FileName)) return true;
            // Reopen in the same folder after the warning, outside the native FileOk callback.
            dialog.InitialDirectory = Path.GetDirectoryName(dialog.FileName);
            dialog.FileName = Path.GetFileName(dialog.FileName);
            MessageBox.Show(this, "Existing files are preserved. Enter a new filename in the same folder, or choose another folder.", "Choose a new filename", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        return false;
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
        if (StaffGrid.SelectedItem is not StaffAccount account) { SetStatus("Select the staff account whose password needs resetting.", true); return; }
        if (account.Role != StaffRole.Staff) { SetStatus("Use Change my password for the administrator account.", true); return; }
        PasswordBox password = null!, confirmation = null!;
        var form = new LedgerForm(this, "Reset staff password", "Save staff password", () =>
        {
            if (password.Password != confirmation.Password) throw new LedgerException("The new passwords do not match.");
            ledger.ResetStaffPassword(session, account.Id, password.Password);
        });
        form.Context("Reset password for " + account.Username);
        form.Hint("Use 8 to 256 characters. This signs out the staff account. Give the new password to that operator.");
        password = form.Password("New password"); confirmation = form.Password("Confirm new password");
        if (form.ShowDialog() != true) return;
        await Run(async () =>
        {
            await Task.CompletedTask;
            StaffPasswordInput.Clear(); StaffConfirmInput.Clear();
        }, "Staff password reset for " + account.Username + ".");
    }
    private async void ChangePassword_Click(object sender, RoutedEventArgs e)
    {
        if (!CanDiscard()) return;
        var dialog = new ChangePasswordWindow((current, next) => ledger.ChangePassword(session, current, next)) { Owner = this };
        if (dialog.ShowDialog() != true) return;
        await Run(() => { ShowAccess(); return Task.CompletedTask; }, "Password changed. Sign in with your new password.");
    }
    private async Task Run(Func<Task> work, string success, string failureContext = "")
    {
        if (busy) return;
        busy = true; ContentRoot.IsEnabled = false; SignOutButton.IsEnabled = false; SetStatus("Working...");
        try { await work(); SetStatus(success); }
        catch (Exception error) { SetStatus(failureContext + (error is LedgerException ? error.Message : "The operation could not finish. " + error.Message), true); }
        finally { busy = false; ContentRoot.IsEnabled = true; SignOutButton.IsEnabled = true; }
    }
    private void SetStatus(string message, bool error = false)
    {
        StatusText.Text = message; StatusText.Foreground = error ? Brushes.Firebrick : (Brush)FindResource("Ink");
        if (error && Workspace.SelectedIndex == 0 && HasDraft())
        {
            MemberError.Text = message;
            if (message.Contains("Member ID", StringComparison.OrdinalIgnoreCase)) Dispatcher.BeginInvoke(() => { MemberIdInput.Focus(); MemberIdInput.SelectAll(); });
        }
    }
    private void Workspace_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (ReferenceEquals(e.Source, Workspace) && session != Guid.Empty) SetStatus("");
    }
    protected override void OnClosing(CancelEventArgs e)
    {
        if (busy) { e.Cancel = true; SetStatus("Wait for the current operation to finish before closing."); }
        else if (!CanDiscard()) e.Cancel = true;
        base.OnClosing(e);
    }
}
