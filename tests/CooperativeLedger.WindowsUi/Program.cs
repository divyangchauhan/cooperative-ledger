using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;
using Microsoft.Data.Sqlite;

namespace CooperativeLedger.WindowsUi;

internal static class Program
{
    private static Process process = null!;
    private static string executable = "";
    private static string folder = "";
    private static int passed;
    private const string AdminPassword = "Synthetic-admin-42";
    private const string StaffPassword = "Synthetic-staff-42";
    private static AutomationElement Root => AutomationElement.RootElement;

    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length != 1) { Console.Error.WriteLine("Pass the published application executable."); return 2; }
        executable = Path.GetFullPath(args[0]);
        folder = Path.GetFullPath(Path.Combine("artifacts", "windows-ui-" + DateTime.Now.ToString("yyyyMMdd-HHmmss")));
        Directory.CreateDirectory(folder);
        Console.WriteLine("Evidence: " + folder);
        try
        {
            Launch();
            Fill("SocietyInput", "UI Test Housing Society"); Fill("UsernameInput", "admin");
            Fill("PasswordInput", AdminPassword); Fill("ConfirmPasswordInput", AdminPassword);
            Click("Create administrator"); Status("Society created"); Pass("Initial administrator setup"); Capture("01-register");
            Fill("MemberIdInput", "0012"); Fill("MemberNameInput", "Asha Shah"); Fill("JoiningDateInput", "16 July 2024"); Click("Save member"); Status("Member saved");
            Check(Query("SELECT member_id FROM members") == "0012", "Member ID preserves leading zeros");
            Fill("MemberIdInput", "0012"); Fill("MemberNameInput", "Duplicate"); Click("Save member"); Status("already in use"); Pass("Duplicate member ID rejected");
            Click("Cancel"); Click("Yes", "Unsaved member");
            Fill("SearchInput", "asha"); Click("Search"); Status("Register refreshed");
            SelectRow("MembersGrid", "Asha Shah"); Click("Edit selected");
            Fill("MemberNameInput", "Asha S. Shah"); Click("Save member"); Status("Member saved");
            Check(Query("SELECT full_name FROM members") == "Asha S. Shah", "Member search and edit");
            VerifyDues();
            Tab("Accounts"); Fill("StaffUsernameInput", "operator"); Fill("StaffPasswordInput", StaffPassword); Fill("StaffConfirmInput", StaffPassword);
            Click("Create staff account"); Status("Staff account created"); Pass("Staff account creation");
            Tab("Backup and export"); Click("Back up now"); SaveDialog("Save a complete backup", "baseline.sqlite"); Status("Backup saved");
            Check(File.Exists(Path.Combine(folder, "baseline.sqlite")), "Native backup save dialog and file creation");
            Click("Export all to Excel"); SaveDialog("Export all to Excel", "export.xlsx"); Status("Excel export saved");
            using (var zip = ZipFile.OpenRead(Path.Combine(folder, "export.xlsx"))) Check(zip.GetEntry("xl/workbook.xml") != null, "Native Excel export dialog produces a workbook");
            Capture("02-backup-export");
            Click("Back up now"); SaveDialog("Save a complete backup", "baseline.sqlite"); Status("Existing files are preserved"); Pass("Existing backup cannot be overwritten");
            Click("Export all to Excel"); SaveDialog("Export all to Excel", "export.xlsx"); Status("Existing files are preserved"); Pass("Existing export cannot be overwritten");
            Click("Back up now"); Click("Cancel", "Save a complete backup"); Pass("Cancel native backup dialog");
            Tab("Accounts"); SelectRow("StaffGrid", "operator");
            Fill("StaffPasswordInput", "Reset-staff-password"); Fill("StaffConfirmInput", "Reset-staff-password");
            Click("Reset selected staff password"); Status("Staff password reset"); Pass("Administrator resets staff password");
            Click("Sign out"); Fill("UsernameInput", "operator"); Fill("PasswordInput", StaffPassword); Click("Sign in"); Status("incorrect"); Pass("Old staff password rejected");
            SignIn("operator", "Reset-staff-password");
            Tab("Membership dues"); Check(Window().FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, "Add fee policy")) == null, "Staff cannot configure fee policies");
            Tab("Accounts"); Check(Window().FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, "Create staff account")) == null, "Staff account administration hidden");
            Click("Change my password");
            PasswordDialog("Current password", "Reset-staff-password"); PasswordDialog("New password", "Changed-staff-password"); PasswordDialog("Confirm new password", "Changed-staff-password");
            Click("Change password", "Change my password"); Status("Password changed"); Pass("Staff changes own password and is signed out");
            SignIn("operator", "Changed-staff-password"); Tab("Backup and export");
            Check(Window().FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, "Choose backup to restore")) == null, "Staff restore action hidden");
            Click("Export all to Excel"); SaveDialog("Export all to Excel", "staff-export.xlsx"); Status("Excel export saved"); Pass("Staff Excel export");
            Click("Sign out"); SignIn("admin", AdminPassword); Tab("Members");
            Fill("MemberIdInput", "0020"); Fill("MemberNameInput", "Later member"); Click("Save member"); Status("Member saved");
            Check(Query("SELECT COUNT(*) FROM members") == "2", "Later record exists before restore");
            Tab("Backup and export"); File.WriteAllText(Path.Combine(folder, "corrupt.sqlite"), "invalid backup");
            Click("Choose backup to restore"); FileDialog("Choose a complete backup", "corrupt.sqlite", "Open"); Click("Yes", "Restore backup"); Status("supported ledger format");
            Check(Query("SELECT COUNT(*) FROM members") == "2", "Corrupt backup leaves current records untouched");
            Click("Choose backup to restore"); FileDialog("Choose a complete backup", "baseline.sqlite", "Open"); Click("No", "Restore backup");
            Check(Query("SELECT COUNT(*) FROM members") == "2", "Cancelled restore leaves records untouched");
            Click("Choose backup to restore"); FileDialog("Choose a complete backup", "baseline.sqlite", "Open"); Click("Yes", "Restore backup"); Click("OK", "Restore complete"); Status("Backup restored");
            Check(Query("SELECT COUNT(*) FROM members") == "1", "Restore replaces live records");
            Check(Query("SELECT SUM(amount_paise) FROM dues_payments") == "6000", "Restore preserves posted dues payments");
            Check(Directory.GetFiles(Path.Combine(folder, "data", "BeforeRestore"), "*.sqlite").Length == 1, "Restore retains previous database");
            SignIn("operator", StaffPassword); Pass("Restored staff credentials work");
            Capture("03-restored-register");
            CloseApp(); Launch(); SignIn("admin", AdminPassword); Check(Query("SELECT COUNT(*) FROM members") == "1", "Restart preserves records and administrator login");
            CheckSecondInstance();
            CloseApp(); File.WriteAllText(Path.Combine(folder, "data", "ledger.sqlite"), "damaged database"); Launch();
            Click("Yes", "Recover ledger"); FileDialog("Choose a backup to recover", "baseline.sqlite", "Open"); Click("Yes", "Confirm recovery"); Click("OK", "Recovery complete");
            SignIn("admin", AdminPassword); Check(Query("SELECT COUNT(*) FROM members") == "1", "Startup recovery restores a damaged database");
            Check(Directory.GetFiles(Path.Combine(folder, "data", "BeforeRestore"), "*.sqlite").Length == 2, "Startup recovery preserves damaged file");
            CloseApp();
            Console.WriteLine($"PASS: {passed} real Windows UI checks.");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            try { Dump(); Capture("failure"); } catch (Exception detail) { Console.Error.WriteLine(detail.Message); }
            return 1;
        }
        finally { if (process is not null && !process.HasExited) process.Kill(); }
    }

    private static void VerifyDues()
    {
        Tab("Membership dues");
        Check(Id("FeeNotice").Current.Name.Contains("Add fee policy", StringComparison.Ordinal), "Missing fee setup is visible before calculation");
        Check(!Id("CalculateButton").Current.IsEnabled && !Id("PostButton").Current.IsEnabled, "Unconfigured charges cannot be calculated or posted");
        Click("Add fee policy");
        FormFill("Fee policy", "Effective from", "1 January 2024");
        FormFill("Fee policy", "Monthly fee in INR", "310"); FormFill("Fee policy", "Yearly fee in INR", "3660");
        FormChoice("Fee policy", "Partial-period fee", 1); Click("Save fee policy", "Fee policy"); DuesStatus("Fee policy saved");
        Check(Query("SELECT joining_mode FROM fee_policies") == "Prorated", "Administrator configures fees and prorating");
        Fill("PeriodDate", "20 July 2024"); Click("Calculate charge");
        Check(Id("QuoteText").Current.Name.Contains("160.00", StringComparison.Ordinal), "UI preview prorates 16 inclusive days to INR 160");
        Click("Post charge"); DuesStatus("Charge recorded"); Click("Post charge"); DuesStatus("Charge recorded");
        Check(Query("SELECT COUNT(*) FROM dues_assessments") == "1", "Repeated UI charge generation is idempotent");
        Check(Query("SELECT due_date FROM dues_assessments") == "2024-07-01", "Calendar due date defaults to the first");
        SelectRow("DuesGrid", "0012"); Click("Record payment");
        FormFill("Dues payment", "Payment in INR", "60"); FormFill("Dues payment", "Payment date", "21 July 2024");
        FormFill("Dues payment", "Receipt or reference", "0001"); Click("Save payment", "Dues payment"); DuesStatus("Payment recorded");
        Check(Query("SELECT SUM(amount_paise) FROM dues_payments") == "6000", "Partial dues payment saved through UI");
        SelectRow("DuesGrid", "0012"); Click("Record payment"); FormFill("Dues payment", "Payment in INR", "100.01"); Click("Save payment", "Dues payment");
        Check(Window("Dues payment").FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, "The payment exceeds this charge's remaining balance.")) != null,
            "Payment form rejects overpayment");
        Click("Cancel", "Dues payment");
        Click("Year and past dues"); FormFill("Year and past dues", "History as of", "31 December 2024");
        var history = Window("Year and past dues");
        var historyGrid = Find(history, new PropertyCondition(AutomationElement.AutomationIdProperty, "HistoryGrid"));
        Check(((GridPattern)historyGrid.GetCurrentPattern(GridPattern.Pattern)).Current.RowCount == 6, "Monthly history includes all six periods since joining");
        var totals = Find(history, new PropertyCondition(AutomationElement.AutomationIdProperty, "HistoryTotals"));
        Check(totals.Current.Name.Contains("1 unpaid period", StringComparison.Ordinal) && totals.Current.Name.Contains("100.00", StringComparison.Ordinal), "History shows partial-payment arrears and unpaid count");
        Check(Find(history, new PropertyCondition(AutomationElement.AutomationIdProperty, "HistoryUnposted")).Current.Name.Contains("5 periods", StringComparison.Ordinal), "History exposes five unposted months");
        FormChoice("Year and past dues", "Period start year", 1);
        Check(((GridPattern)historyGrid.GetCurrentPattern(GridPattern.Pattern)).Current.RowCount == 6, "Year filter preserves the whole monthly year");
        Capture("05-monthly-history");
        var july = historyGrid.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.DataItem)).Cast<AutomationElement>().First();
        ((SelectionItemPattern)july.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
        Click("Open selected period", "Year and past dues"); DuesStatus("Posted period selected");
        Click("Record payment"); Check(Window("Dues payment") != null, "History opens a posted period for payment"); Click("Cancel", "Dues payment");
        Click("Membership dates"); FormFill("Membership dates", "Membership start", "15 August 2024");
        FormFill("Membership dates", "Membership end", "14 August 2027"); FormChoice("Membership dates", "Billing basis", 1);
        Click("Save membership", "Membership dates"); DuesStatus("Membership dates saved");
        Check(Query("SELECT billing_basis FROM members") == "Anniversary", "Per-member anniversary dates saved");
        Fill("PeriodDate", "20 August 2024"); Click("Post charge"); DuesStatus("Charge recorded");
        Check(Query("SELECT due_date FROM dues_assessments WHERE period_start='2024-08-15'") == "2024-08-15", "Anniversary charge is due on period start");
        Click("Add fee policy"); FormFill("Fee policy", "Effective from", "1 January 2025");
        FormFill("Fee policy", "Monthly fee in INR", "620"); FormFill("Fee policy", "Yearly fee in INR", "7320"); FormFill("Fee policy", "Calendar due day", "5");
        Click("Save fee policy", "Fee policy"); DuesStatus("Fee policy saved");
        Click("Membership dates"); FormChoice("Membership dates", "Billing frequency", 1); Click("Save membership", "Membership dates"); DuesStatus("Membership dates saved");
        Fill("PeriodDate", "20 August 2025"); Click("Post charge"); DuesStatus("Charge recorded");
        Check(Query("SELECT amount_paise FROM dues_assessments WHERE period_start='2025-08-15'") == "732000", "Yearly anniversary uses the effective yearly fee");
        Check(Query("SELECT amount_paise FROM dues_assessments WHERE period_start='2024-07-01'") == "16000", "Fee and membership changes preserve historical assessments");
        Click("Year and past dues"); FormFill("Year and past dues", "History as of", "4 December 2026");
        FormChoice("Year and past dues", "Period start year", 2); // All years, 2026, 2025, 2024
        var older = Find(Window("Year and past dues"), new PropertyCondition(AutomationElement.AutomationIdProperty, "OlderDues"));
        Check(older.Current.Name.Contains("410.00", StringComparison.Ordinal), "Yearly view retains the earlier unpaid balance");
        Capture("06-yearly-history"); Click("Close", "Year and past dues");
        Capture("04-membership-dues");
    }
    private static void DuesStatus(string text) => Wait(() => Id("DuesStatus").Current.Name.Contains(text, StringComparison.Ordinal), "dues status " + text);
    private static void FormFill(string window, string name, string value)
    {
        var field = Window(window).FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, name))
            .Cast<AutomationElement>().First(e => e.TryGetCurrentPattern(ValuePattern.Pattern, out _));
        ((ValuePattern)field.GetCurrentPattern(ValuePattern.Pattern)).SetValue(value);
    }
    private static void FormChoice(string window, string name, int index)
    {
        var combo = Named(Window(window), name, ControlType.ComboBox); combo.SetFocus();
        System.Windows.Forms.SendKeys.SendWait("{HOME}" + string.Concat(Enumerable.Repeat("{DOWN}", index)));
    }

    private static void Launch()
    {
        var start = new ProcessStartInfo(executable) { UseShellExecute = false };
        start.ArgumentList.Add("--data-dir"); start.ArgumentList.Add(Path.Combine(folder, "data"));
        process = Process.Start(start)!;
        Wait(() => Windows().Length > 0, "application window");
    }
    private static AutomationElement[] Windows() => Root.FindAll(TreeScope.Children,
        new PropertyCondition(AutomationElement.ProcessIdProperty, process.Id)).Cast<AutomationElement>()
        .SelectMany(w => new[] { w }.Concat(w.FindAll(TreeScope.Descendants,
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Window)).Cast<AutomationElement>()))
        .GroupBy(w => w.Current.NativeWindowHandle).Select(g => g.First()).ToArray();
    private static AutomationElement Window(string name = "Cooperative Ledger")
    {
        AutomationElement? result = null;
        Wait(() => (result = Windows().SingleOrDefault(w => w.Current.Name == name)) != null, "window " + name);
        return result!;
    }
    private static AutomationElement Find(AutomationElement root, Condition condition)
    {
        AutomationElement? result = null;
        Wait(() => (result = root.FindFirst(TreeScope.Descendants, condition)) != null, "control " + condition);
        return result!;
    }
    private static AutomationElement Id(string id) => Find(Window(), new PropertyCondition(AutomationElement.AutomationIdProperty, id));
    private static AutomationElement Named(AutomationElement root, string name, ControlType? type = null) => Find(root, type is null
        ? new PropertyCondition(AutomationElement.NameProperty, name)
        : new AndCondition(new PropertyCondition(AutomationElement.NameProperty, name), new PropertyCondition(AutomationElement.ControlTypeProperty, type)));
    private static void Fill(string id, string value) => ((ValuePattern)Id(id).GetCurrentPattern(ValuePattern.Pattern)).SetValue(value);
    private static void Click(string name, string window = "Cooperative Ledger")
    {
        var button = Named(Window(window), name, ControlType.Button);
        var action = Task.Run(() => ((InvokePattern)button.GetCurrentPattern(InvokePattern.Pattern)).Invoke());
        if (!action.Wait(TimeSpan.FromSeconds(3))) return; // A modal may keep the provider invocation open.
        action.GetAwaiter().GetResult();
    }
    private static void Tab(string name) => ((SelectionItemPattern)Named(Window(), name, ControlType.TabItem).GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
    private static void Status(string text) => Wait(() => Id("StatusText").Current.Name.Contains(text, StringComparison.Ordinal), "status " + text);
    private static void SelectRow(string grid, string text)
    {
        var row = Id(grid).FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.DataItem))
            .Cast<AutomationElement>().FirstOrDefault(r => r.Current.Name.Contains(text, StringComparison.Ordinal)
                || r.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, text)) != null);
        if (row is null) throw new InvalidOperationException("Row not found: " + text);
        ((SelectionItemPattern)row.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
    }
    private static void SaveDialog(string title, string filename) => FileDialog(title, filename, "Save");
    private static void FileDialog(string title, string filename, string action)
    {
        var dialog = Window(title);
        var edits = dialog.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit)).Cast<AutomationElement>().ToArray();
        File.WriteAllLines(Path.Combine(folder, "file-dialog-fields.txt"), edits.Select(e => $"id={e.Current.AutomationId}, name={e.Current.Name}"));
        var edit = edits.FirstOrDefault(e => e.Current.Name == "File name:") ?? edits.FirstOrDefault(e => e.Current.AutomationId == "1001");
        if (edit is null) throw new InvalidOperationException("File name input not found in " + title);
        SetForegroundWindow(new IntPtr(dialog.Current.NativeWindowHandle));
        edit.SetFocus();
        System.Windows.Forms.SendKeys.SendWait("^a");
        System.Windows.Forms.SendKeys.SendWait(Path.Combine(folder, filename));
        System.Windows.Forms.SendKeys.SendWait("{TAB}");
        Capture("file-dialog");
        if (action == "Open") { edit.SetFocus(); System.Windows.Forms.SendKeys.SendWait("{ENTER}"); }
        else Click(action, title);
    }
    private static void SignIn(string username, string password)
    {
        Fill("UsernameInput", username); Fill("PasswordInput", password); Click("Sign in"); Status("Signed in.");
    }
    private static void PasswordDialog(string name, string value)
        => ((ValuePattern)Named(Window("Change my password"), name, ControlType.Edit).GetCurrentPattern(ValuePattern.Pattern)).SetValue(value);
    private static void CloseApp()
    {
        ((WindowPattern)Window().GetCurrentPattern(WindowPattern.Pattern)).Close();
        if (!process.WaitForExit(10000)) throw new TimeoutException("Application did not close.");
    }
    private static void CheckSecondInstance()
    {
        var first = process;
        try
        {
            Launch();
            var text = Window().FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text))
                .Cast<AutomationElement>().Any(e => e.Current.Name.Contains("already in use", StringComparison.Ordinal));
            Check(text, "Second application instance is refused"); Click("OK");
            if (!process.WaitForExit(5000)) throw new TimeoutException("Second instance did not exit.");
        }
        finally { if (!process.HasExited) process.Kill(); process = first; }
    }
    private static string Query(string sql)
    {
        using var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = Path.Combine(folder, "data", "ledger.sqlite"), Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
        db.Open(); using var command = db.CreateCommand(); command.CommandText = sql; return Convert.ToString(command.ExecuteScalar())!;
    }
    private static void Wait(Func<bool> condition, string label)
    {
        var timer = Stopwatch.StartNew();
        while (timer.Elapsed < TimeSpan.FromSeconds(15))
        {
            try { if (condition()) return; } catch (ElementNotAvailableException) { }
            Thread.Sleep(100);
        }
        throw new TimeoutException("Timed out waiting for " + label);
    }
    private static void Pass(string message) { passed++; Console.WriteLine("PASS: " + message); }
    private static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); Pass(message); }
    private static void Dump()
    {
        using var output = new StreamWriter(Path.Combine(folder, "tree.txt"));
        foreach (var window in Windows())
        {
            output.WriteLine("WINDOW " + window.Current.Name);
            foreach (AutomationElement element in window.FindAll(TreeScope.Descendants, Condition.TrueCondition))
            {
                var c = element.Current;
                output.WriteLine($"{c.ControlType.ProgrammaticName} id={c.AutomationId} name={(c.IsPassword ? "[password]" : c.Name)} offscreen={c.IsOffscreen}");
            }
        }
    }
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr handle);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr handle, out Rect rect);
    [StructLayout(LayoutKind.Sequential)] private struct Rect { public int Left, Top, Right, Bottom; }
    private static void Capture(string name)
    {
        var handle = new IntPtr(Windows().Last().Current.NativeWindowHandle);
        SetForegroundWindow(handle); Thread.Sleep(200); GetWindowRect(handle, out var r);
        using var bitmap = new Bitmap(r.Right - r.Left, r.Bottom - r.Top);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.CopyFromScreen(r.Left, r.Top, 0, 0, bitmap.Size);
        bitmap.Save(Path.Combine(folder, name + ".png"), ImageFormat.Png);
    }
}
