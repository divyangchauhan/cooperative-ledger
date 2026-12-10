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

internal static partial class Program
{
    private static Process process = null!;
    private static string executable = "";
    private static string folder = "";
    private static int passed;
    private static int step;
    private static readonly bool BackgroundReview = Environment.GetEnvironmentVariable("LEDGER_BACKGROUND_REVIEW") == "1";
    private static readonly bool Review = Environment.GetEnvironmentVariable("LEDGER_UX_REVIEW") == "1";
    private static readonly bool Updated = Environment.GetEnvironmentVariable("LEDGER_UX_BASELINE") != "1";
    private static readonly bool Round2 = Updated && Environment.GetEnvironmentVariable("LEDGER_UX_ROUND") != "1";
    private static readonly bool Round4 = Updated && (!int.TryParse(Environment.GetEnvironmentVariable("LEDGER_UX_ROUND"), out var round) || round >= 4);
    private const string AdminPassword = "Synthetic-admin-42";
    private const string StaffPassword = "Synthetic-staff-42";
    private static AutomationElement Root => AutomationElement.RootElement;

    [STAThread]
    private static int Main(string[] args)
    {
        if (BackgroundReview)
        {
            var log = Environment.GetEnvironmentVariable("LEDGER_BACKGROUND_LOG") ?? throw new InvalidOperationException("Background log required.");
            var writer = new StreamWriter(log) { AutoFlush = true }; Console.SetOut(writer); Console.SetError(writer);
            AssertIsolatedDesktop();
            if (args.Length != 2 || args[1] is not ("--visual" or "--savings" or "--core-background"))
                throw new InvalidOperationException("Only control-based visual and savings journeys are allowed in background mode.");
        }
        if (args.Length is < 1 or > 2) { Console.Error.WriteLine("Pass the published application executable, optionally --journeys."); return 2; }
        executable = Path.GetFullPath(args[0]);
        folder = Path.GetFullPath(Path.Combine("artifacts", "windows-ui-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Environment.ProcessId));
        Directory.CreateDirectory(folder);
        Console.WriteLine("Evidence: " + folder);
        try
        {
            if (args.Length == 2 && args[1] == "--excel") { ExcelImportJourney(); return 0; }
            if (args.Length == 2 && args[1] == "--simple-excel") { SimpleExcelJourney(); return 0; }
            if (args.Length == 2 && args[1] == "--locations") { LocationJourney(); return 0; }
            if (args.Length == 2 && args[1] == "--store") { StoreScreenshots(); return 0; }
            if (args.Length == 2 && args[1] == "--core-background") { if (!BackgroundReview) throw new InvalidOperationException("Requires isolated desktop."); BackgroundCore(); return 0; }
            if (args.Length == 2 && args[1] == "--journeys") { Journeys(); return 0; }
            if (args.Length == 2 && args[1] == "--dues")
            {
                Launch(); Fill("SocietyInput", "Dues Workspace Test"); Fill("UsernameInput", "admin");
                Fill("PasswordInput", AdminPassword); Fill("ConfirmPasswordInput", AdminPassword);
                Click("Create administrator"); Status("Society created");
                Fill("MemberIdInput", "0012"); Fill("MemberNameInput", "Asha Shah"); Fill("JoiningDateInput", "16 July 2024"); Click("Save member"); Status("Member saved");
                VerifyDues(); Console.WriteLine($"PASS: {passed} dues Windows UI checks."); return 0;
            }
            if (args.Length == 2 && args[1] == "--loans")
            {
                Launch(); Fill("SocietyInput", "Loans Workspace Test"); Fill("UsernameInput", "admin");
                Fill("PasswordInput", AdminPassword); Fill("ConfirmPasswordInput", AdminPassword);
                Click("Create administrator"); Status("Society created");
                Fill("MemberIdInput", "0012"); Fill("MemberNameInput", "Meera Shah"); Fill("JoiningDateInput", "1 January 2024"); Click("Save member"); Status("Member saved");
                VerifyLoans(); VerifyMonthlyLoan(); Console.WriteLine($"PASS: {passed} loans Windows UI checks."); return 0;
            }
            if (args.Length == 2 && args[1] == "--files") { FileRecovery(); return 0; }
            if (args.Length == 2 && args[1] == "--savings") { SavingsJourney(); return 0; }
            if (args.Length == 2 && args[1] == "--visual") { VisualReview(); return 0; }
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
            VerifyLoans();
            VerifyMonthlyLoan();
            VerifyMemberDetails();
            Tab("Accounts"); Fill("StaffUsernameInput", "operator"); Fill("StaffPasswordInput", StaffPassword); Fill("StaffConfirmInput", StaffPassword);
            Click("Create staff account"); Status("Staff account created"); Pass("Staff account creation");
            Tab("Backup and export"); Click("Back up now"); SaveDialog("Save a complete backup", "baseline.sqlite"); Status("Backup saved");
            Check(File.Exists(Path.Combine(folder, "baseline.sqlite")), "Native backup save dialog and file creation");
            Click("Export all to Excel"); SaveDialog("Export all to Excel", "export.xlsx"); Status("Excel export saved");
            using (var zip = ZipFile.OpenRead(Path.Combine(folder, "export.xlsx"))) Check(zip.GetEntry("xl/workbook.xml") != null, "Native Excel export dialog produces a workbook");
            Capture("02-backup-export");
            Click("Back up now"); SaveDialog("Save a complete backup", "baseline.sqlite");
            if (Round2) { Click("OK", "Choose a new filename"); SaveDialog("Save a complete backup", "backup-renamed.sqlite"); Status("Backup saved"); }
            else Status("Existing files are preserved");
            Pass("Existing backup cannot be overwritten");
            Click("Export all to Excel"); SaveDialog("Export all to Excel", "export.xlsx");
            if (Round2) { Click("OK", "Choose a new filename"); SaveDialog("Export all to Excel", "export-renamed.xlsx"); Status("Excel export saved"); }
            else Status("Existing files are preserved");
            Pass("Existing export cannot be overwritten");
            Click("Back up now"); Click("Cancel", "Save a complete backup"); Pass("Cancel native backup dialog");
            Tab("Accounts"); SelectRow("StaffGrid", "operator");
            if (!Round2) { Fill("StaffPasswordInput", "Reset-staff-password"); Fill("StaffConfirmInput", "Reset-staff-password"); }
            Click("Reset selected staff password");
            if (Round2)
            {
                FormFill("Reset staff password", "New password", "Reset-staff-password"); FormFill("Reset staff password", "Confirm new password", "Reset-staff-password");
                Click("Save staff password", "Reset staff password");
            }
            Status("Staff password reset"); Pass("Administrator resets staff password");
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
            Check(Query("SELECT reference || ':' || annual_rate FROM loans WHERE reference='00001'") == "00001:12.3456", "Restore preserves approved loan terms");
            Check(Query("SELECT SUM(json_extract(payload,'$.PrincipalPaise')) FROM loan_entries WHERE json_extract(payload,'$.Kind')=2") == "1808514", "Restore preserves loan payment allocations");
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

    private static void VerifyMemberDetails()
    {
        Tab("Members"); SelectRow("MembersGrid", "0012");
        var row = Id("MembersGrid").FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.DataItem))
            .Cast<AutomationElement>().Single();
        if (BackgroundReview) Click("View details");
        else
        {
        SetForegroundWindow(new IntPtr(Window().Current.NativeWindowHandle));
        var bounds = row.Current.BoundingRectangle;
        SetCursorPos((int)bounds.Left + 70, (int)(bounds.Top + bounds.Height / 2));
        mouse_event(2, 0, 0, 0, UIntPtr.Zero); mouse_event(4, 0, 0, 0, UIntPtr.Zero);
        mouse_event(2, 0, 0, 0, UIntPtr.Zero); mouse_event(4, 0, 0, 0, UIntPtr.Zero);
        }
        var details = Window("Member details");
        var identifier = details.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, "DetailsIdentifier"))
            ?? Find(details, new PropertyCondition(AutomationElement.AutomationIdProperty, "DetailsHeading"));
        Check(identifier.Current.Name.Contains("0012",StringComparison.Ordinal), BackgroundReview ? "View details opens the chosen member through control invocation" : "Double-clicking a member opens that member's details");
        Check(Find(details,new PropertyCondition(AutomationElement.AutomationIdProperty,"DetailsDuesSummary")).Current.Name.Contains("7,730.00",StringComparison.Ordinal), "Member details include posted membership balances");
        Check(((GridPattern)Find(details,new PropertyCondition(AutomationElement.AutomationIdProperty,"MemberDuesGrid")).GetCurrentPattern(GridPattern.Pattern)).Current.RowCount > 1, "Member details show past and unposted dues periods");
        ((SelectionItemPattern)Named(details,"Loans",ControlType.TabItem).GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
        var loans = Find(details,new PropertyCondition(AutomationElement.AutomationIdProperty,"MemberLoansGrid"));
        Check(((GridPattern)loans.GetCurrentPattern(GridPattern.Pattern)).Current.RowCount == 2, "Member details show both of the member's loans");
        var summary = Find(details,new PropertyCondition(AutomationElement.AutomationIdProperty,"DetailsLoanSummary")).Current.Name;
        Check(summary.Contains("81,914.86",StringComparison.Ordinal) && summary.Contains("1 loans not calculated",StringComparison.Ordinal), "Member overview separates calculated balances from register-only loans");
        Capture("11-member-details"); Click("Open selected loan","Member details");
        Check(Find(Window("Loan ledger"),new PropertyCondition(AutomationElement.AutomationIdProperty,"LoanHeading")).Current.Name.Contains("monthly-1",StringComparison.Ordinal), "Member details open the selected loan ledger");
        Click("Close","Loan ledger");
        ((SelectionItemPattern)Named(Window("Member details"),"Membership dues",ControlType.TabItem).GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
        Click("Open membership dues","Member details");
        Wait(() => Id("TermsText").Current.Name.Contains("Member 0012", StringComparison.Ordinal), "member selected from details");
        Check(Id("MemberHeading").Current.Name == "Asha S. Shah" &&
            ((SelectionPattern)Id("MemberChoice").GetCurrentPattern(SelectionPattern.Pattern)).Current.GetSelection().Single().Current.Name.Contains("0012", StringComparison.Ordinal),
            "Member details open dues with the correct member selected");
        Check(Id("TermsText").Current.Name.Contains("Anniversary",StringComparison.Ordinal), "Member details open dues with the correct member and billing basis selected");
        if (BackgroundReview) { Console.WriteLine("UNTESTED: Physical double-click and Enter navigation in background mode."); return; }
        Tab("Members"); SelectRow("MembersGrid", "0012"); Id("MembersGrid").SetFocus();
        System.Windows.Forms.SendKeys.SendWait("{ENTER}");
        Check(Window("Member details") != null, "Enter opens member details from the register");
        Click("Close", "Member details");
    }

    private static void VerifyMonthlyLoan()
    {
        Tab("Loans"); Click("Record disbursed loan");
        FormFill("Record disbursed loan", "Loan reference", "monthly-1"); FormFill("Record disbursed loan", "Original principal INR", "100000");
        FormFill("Record disbursed loan", "Approved annual rate %", "12"); FormFill("Record disbursed loan", "Approval date", "1 January 2026");
        FormFill("Record disbursed loan", "Disbursement date", "1 January 2026"); FormFill("Record disbursed loan", "First installment date", "1 February 2026");
        FormFill("Record disbursed loan", "Agreed installment INR", "5000"); Click("Save loan", "Record disbursed loan");
        Wait(() => Id("LoanStatus").Current.Name.Contains("Loan recorded", StringComparison.Ordinal), "monthly loan saved");
        Click("Enable approved monthly policy");
        Wait(() => Query("SELECT rules_version FROM loans WHERE reference='monthly-1'") == "monthly-principal-v1", "policy saved");
        Check(Query("SELECT rules_version FROM loans WHERE reference='monthly-1'") == "monthly-principal-v1", "Administrator enables the approved monthly policy");
        void Pay(string date, string amount, string reference)
        {
            Click("Record payment", "Cooperative Ledger"); FormFill("Loan payment", "Receipt date", date);
            FormFill("Loan payment", "Payment INR", amount); FormFill("Loan payment", "Receipt reference", reference);
            Click("Save loan payment", "Loan payment");
            Wait(() => Query("SELECT COUNT(*) FROM loan_entries WHERE json_extract(payload,'$.Kind')=2 AND json_extract(payload,'$.Reference')='" + reference + "'") == "1", "receipt committed");
            Wait(() => Find(Window("Cooperative Ledger"), new PropertyCondition(AutomationElement.AutomationIdProperty, "LoanLedgerStatus")).Current.Name.Contains("Payment recorded", StringComparison.Ordinal), "loan receipt saved");
        }
        Pay("10 February 2026", "5000", "late"); Pay("1 March 2026", "500", "partial");
        Check(Query("SELECT SUM(json_extract(payload,'$.InterestPaise')) FROM loan_entries WHERE json_extract(payload,'$.Kind')=2") == "151918", "Late and partial receipts allocate the expected interest");
        FormFill("Cooperative Ledger", "Loan balances as of", "2 March 2026"); Click("Refresh loan balances", "Cooperative Ledger");
        var totals = Find(Window("Cooperative Ledger"), new PropertyCondition(AutomationElement.AutomationIdProperty, "LoanTotals")).Current.Name;
        Check(totals.Contains("395.68", StringComparison.Ordinal) && totals.Contains("4,500.00", StringComparison.Ordinal), "Partial installment stays open with unpaid interest and overdue balance");
        Pay("15 March 2026", "14500", "extra"); Click("Post monthly interest", "Cooperative Ledger");
        FormFill("Post loan interest", "Close through month end", "31 March 2026"); ConfirmInterestReceipts(); Click("Post interest", "Post loan interest");
        Wait(() => Query("SELECT COUNT(*) FROM loan_entries WHERE json_extract(payload,'$.Kind')=0 AND json_extract(payload,'$.Date')='2026-03-31'") == "1", "March interest committed");
        FormFill("Cooperative Ledger", "Loan balances as of", "2 April 2026"); Click("Refresh loan balances", "Cooperative Ledger");
        totals = Find(Window("Cooperative Ledger"), new PropertyCondition(AutomationElement.AutomationIdProperty, "LoanTotals")).Current.Name;
        Check(totals.Contains("81,914.86", StringComparison.Ordinal) && totals.Contains("899.78", StringComparison.Ordinal), "Monthly loan UI matches approved principal and posted interest");
        Capture("10-monthly-loan-ledger");
        Click("Record payment", "Cooperative Ledger"); FormFill("Loan payment", "Receipt date", "20 March 2026"); FormFill("Loan payment", "Payment INR", "100");
        Click("Save loan payment", "Loan payment");
        Check(Window("Loan payment").FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text))
            .Cast<AutomationElement>().Any(e => e.Current.Name.Contains("Backdated corrections", StringComparison.Ordinal)), "Closed-month receipt is rejected without changing history");
        Click("Cancel", "Loan payment"); Click("← Back to loan register");
    }

    private static void VerifyLoans()
    {
        Tab("Loans"); Click("Record disbursed loan");
        FormFill("Record disbursed loan", "Loan reference", "00001");
        FormFill("Record disbursed loan", "Original principal INR", "100000");
        FormFill("Record disbursed loan", "Approved annual rate %", "12.3456");
        FormFill("Record disbursed loan", "Approval date", "1 January 2024");
        FormFill("Record disbursed loan", "Disbursement date", "10 January 2024");
        FormChoice("Record disbursed loan", "Repayment frequency", 1);
        FormFill("Record disbursed loan", "First installment date", "10 January 2025");
        FormFill("Record disbursed loan", "Agreed installment INR", "20000");
        FormFill("Record disbursed loan", "Notes", "Synthetic approved terms");
        Capture("07-loan-form"); Click("Save loan", "Record disbursed loan");
        Wait(() => Id("LoanStatus").Current.Name.Contains("Loan recorded", StringComparison.Ordinal), "loan saved");
        Check(Query("SELECT reference || ':' || principal_paise || ':' || annual_rate FROM loans") == "00001:10000000:12.3456", "Loan reference, principal and approved rate saved");
        Check(Query("SELECT repayment_frequency || ':' || interest_frequency FROM loans") == "Yearly:Monthly", "Loan repayment and interest posting frequencies are independent");
        Check(Query("SELECT first_installment_on || ':' || installment_paise FROM loans") == "2025-01-10:2000000", "Optional agreed installment terms saved");
        Click("← Back to loan register");
        Fill("LoanSearch", "absent");
        Check(((GridPattern)Id("LoansGrid").GetCurrentPattern(GridPattern.Pattern)).Current.RowCount == 0, "Loan search filters unmatched references");
        Fill("LoanSearch", "shah"); Click("Open loan 00001");
        var detail = Window("Cooperative Ledger").FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text))
            .Cast<AutomationElement>().Select(e => e.Current.Name).ToArray();
        Check(detail.Any(t => t.Contains("Register-only loan", StringComparison.Ordinal)) && detail.Any(t => t.Contains("1,00,000.00", StringComparison.Ordinal)), "Loan details show original principal and pending calculation rules");
        Check(detail.Any(t => t == "12.3456%"), "Loan terms retain the full approved rate precision");
        Capture("08-loan-details");
        Check(!Id("PaymentButton").Current.IsEnabled && !Id("EnablePolicy").Current.IsEnabled,
            "Register-only yearly loan explains unsupported calculations before an action");
        Click("← Back to loan register");
        Click("Record disbursed loan"); FormFill("Record disbursed loan", "Loan reference", "00001");
        FormFill("Record disbursed loan", "Original principal INR", "100"); FormFill("Record disbursed loan", "Approved annual rate %", "12");
        Click("Save loan", "Record disbursed loan");
        Check(Window("Record disbursed loan").FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, "That loan reference is already in use.")) != null, "Duplicate loan reference rejected in the form");
        Click("Cancel", "Record disbursed loan"); Check(Query("SELECT COUNT(*) FROM loans") == "1", "Cancelled loan form leaves register unchanged");
        Capture("09-loan-register");
    }

    private static void VerifyDues()
    {
        Tab("Membership dues");
        // Retain a deliberate legacy monthly record in this regression journey.
        Click("Membership dates"); FormChoice("Membership dates", "Billing frequency", 0);
        Click("Save membership", "Membership dates"); DuesStatus("Membership dates saved");
        Check(Id("FeeNotice").Current.Name.Contains("Add fee policy", StringComparison.Ordinal), "Missing fee setup is visible before calculation");
        Check(!Id("CalculateButton").Current.IsEnabled && !Id("PostButton").Current.IsEnabled, "Unconfigured charges cannot be calculated or posted");
        Click("Add fee policy");
        FormFill("Fee policy", "Effective from", "1 January 2024");
        FormFill("Fee policy", "Monthly fee in INR", "310"); FormFill("Fee policy", "Yearly fee in INR", "3660");
        FormChoice("Fee policy", "Partial-period fee", 1); Click("Save fee policy", "Fee policy"); DuesStatus("Fee policy saved");
        Check(Query("SELECT joining_mode FROM fee_policies") == "Prorated", "Administrator configures fees and prorating");
        Fill("PeriodDate", "20 July 2024"); Click("Calculate charge");
        Check(Id("QuoteText").Current.Name.Contains("160.00", StringComparison.Ordinal), "UI preview prorates 16 inclusive days to INR 160");
        Click("Post charge"); DuesStatus("Charge recorded"); Click("Refresh balances");
        Check(Query("SELECT COUNT(*) FROM dues_assessments") == "1", "Refreshing a posted charge creates no duplicate");
        Check(Query("SELECT due_date FROM dues_assessments") == "2024-07-01", "Calendar due date defaults to the first");
        SelectRow("DuesGrid", "01 Jul 2024");
        Fill("PaymentAmount", "60"); Fill("PaymentDate", "21 July 2024");
        Fill("PaymentReference", "0001"); Click("Record payment"); DuesStatus("Payment recorded");
        Check(Query("SELECT SUM(amount_paise) FROM dues_payments") == "6000", "Partial dues payment saved through UI");
        SelectRow("DuesGrid", "01 Jul 2024"); Fill("PaymentAmount", "100.01"); Click("Record payment");
        Check(Id("DuesStatus").Current.Name.Contains("exceeds", StringComparison.Ordinal),
            "Payment form rejects overpayment");
        Click("Cancel payment");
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
        Click("Open selected period", "Year and past dues");
        Check(Id("PaymentButton").Current.IsEnabled, "History opens a posted period for inline payment"); Click("Cancel payment");
        Click("Membership dates"); FormFill("Membership dates", "Membership start", "15 August 2024");
        FormFill("Membership dates", "Membership end", "14 August 2027"); FormChoice("Membership dates", "Billing basis", 1);
        Click("Save membership", "Membership dates"); DuesStatus("Membership dates saved");
        Check(Query("SELECT billing_basis FROM members") == "Anniversary", "Per-member anniversary dates saved");
        Fill("PeriodDate", "20 August 2024"); Click("Calculate charge"); Click("Post charge"); DuesStatus("Charge recorded");
        Check(Query("SELECT due_date FROM dues_assessments WHERE period_start='2024-08-15'") == "2024-08-15", "Anniversary charge is due on period start");
        Click("Add fee policy"); FormFill("Fee policy", "Effective from", "1 January 2025");
        FormFill("Fee policy", "Monthly fee in INR", "620"); FormFill("Fee policy", "Yearly fee in INR", "7320"); FormFill("Fee policy", "Calendar due day", "5");
        Click("Save fee policy", "Fee policy"); DuesStatus("Fee policy saved");
        Click("Membership dates"); FormChoice("Membership dates", "Billing frequency", 1); Click("Save membership", "Membership dates"); DuesStatus("Membership dates saved");
        Fill("PeriodDate", "20 August 2025"); Click("Calculate charge"); Click("Post charge"); DuesStatus("Charge recorded");
        Check(Query("SELECT amount_paise FROM dues_assessments WHERE period_start='2025-08-15'") == "732000", "Yearly anniversary uses the effective yearly fee");
        Check(Query("SELECT amount_paise FROM dues_assessments WHERE period_start='2024-07-01'") == "16000", "Fee and membership changes preserve historical assessments");
        Click("Year and past dues"); FormFill("Year and past dues", "History as of", "4 December 2026");
        FormChoice("Year and past dues", "Period start year", 2); // All years, 2026, 2025, 2024
        var older = Find(Window("Year and past dues"), new PropertyCondition(AutomationElement.AutomationIdProperty, "OlderDues"));
        Check(older.Current.Name.Contains("410.00", StringComparison.Ordinal), "Yearly view retains the earlier unpaid balance");
        Capture("06-yearly-history"); Click("Close", "Year and past dues");
        Capture("04-membership-dues");
    }
    private static void ConfirmInterestReceipts()
    {
        var checkbox = Window("Post loan interest").FindFirst(TreeScope.Descendants, new AndCondition(
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.CheckBox),
            new PropertyCondition(AutomationElement.NameProperty, "I have entered all receipts through the chosen month.")));
        if (checkbox is null) return; // Archived baseline predates this UI safeguard.
        Trace("Confirm all receipts through the chosen month have been entered", true);
        var toggle = (TogglePattern)checkbox.GetCurrentPattern(TogglePattern.Pattern);
        if (toggle.Current.ToggleState != ToggleState.On) toggle.Toggle();
    }
    private static void DuesStatus(string text) => Wait(() => Id("DuesStatus").Current.Name.Contains(text, StringComparison.Ordinal), "dues status " + text);
    private static void FormFill(string window, string name, string value)
    {
        Trace($"Enter {name} = {(name.Contains("password", StringComparison.OrdinalIgnoreCase) ? "[redacted]" : value)} in {window}");
        if (BackgroundReview && BackgroundAction("set", window, name, value)) return;
        var field = Window(window).FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, name))
            .Cast<AutomationElement>().First(e => e.TryGetCurrentPattern(ValuePattern.Pattern, out _));
        ((ValuePattern)field.GetCurrentPattern(ValuePattern.Pattern)).SetValue(value);
    }
    private static void FormChoice(string window, string name, int index)
    {
        if (BackgroundReview)
        {
            Trace($"Choose option {index} for {name} in {window} through control API");
            if (BackgroundAction("choice", window, name, index.ToString())) return;
            var choice = Named(Window(window), name, ControlType.ComboBox);
            ((ExpandCollapsePattern)choice.GetCurrentPattern(ExpandCollapsePattern.Pattern)).Expand();
            var items = choice.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem)).Cast<AutomationElement>().ToArray();
            ((SelectionItemPattern)items[index].GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
            ((ExpandCollapsePattern)choice.GetCurrentPattern(ExpandCollapsePattern.Pattern)).Collapse();
            return;
        }
        Trace($"Choose option {index} for {name} in {window}");
        var combo = Named(Window(window), name, ControlType.ComboBox); combo.SetFocus();
        System.Windows.Forms.SendKeys.SendWait("{HOME}" + string.Concat(Enumerable.Repeat("{DOWN}", index)));
    }

    private static void Launch(string option = "--data-dir", string? location = null)
    {
        location ??= Path.Combine(folder, "data");
        var applicationId = Environment.GetEnvironmentVariable("LEDGER_PACKAGE_AUMID");
        if (!string.IsNullOrWhiteSpace(applicationId))
        {
            var activator = (IApplicationActivationManager)new ApplicationActivationManager();
            try
            {
                Marshal.ThrowExceptionForHR(activator.ActivateApplication(applicationId, option + " \"" + location + "\"", 0, out var processId));
                process = Process.GetProcessById((int)processId);
            }
            finally { Marshal.ReleaseComObject(activator); }
            Wait(() => Windows().Length > 0, "packaged application window");
            return;
        }
        var start = new ProcessStartInfo(executable) { UseShellExecute = false };
        start.ArgumentList.Add(option); start.ArgumentList.Add(location);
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
    private static void Fill(string id, string value)
    {
        if (id == "PeriodDate") OpenBillingTools();
        Trace($"Enter {id} = {(id.Contains("Password") || id.Contains("Confirm") ? "[redacted]" : value)}");
        if (BackgroundReview && BackgroundAction("set", "Cooperative Ledger", id, value, true)) return;
        ((ValuePattern)Id(id).GetCurrentPattern(ValuePattern.Pattern)).SetValue(value);
    }
    private static void OpenBillingTools()
    {
        var expander = Id("BillingTools");
        var pattern = (ExpandCollapsePattern)expander.GetCurrentPattern(ExpandCollapsePattern.Pattern);
        if (pattern.Current.ExpandCollapseState == ExpandCollapseState.Collapsed) pattern.Expand();
    }
    private static void Click(string name, string window = "Cooperative Ledger")
    {
        if (window == "Cooperative Ledger" && name is "Add fee policy" or "Membership dates" or "Year and past dues") OpenBillingTools();
        Trace($"Click {name} in {window}", true);
        if (BackgroundReview && BackgroundAction("invoke", window, name))
        {
            Thread.Sleep(150);
            if (name == "Cancel" && window != "Cooperative Ledger")
            {
                Wait(() => !Windows().Any(w => w.Current.Name == window) || Windows().Any(w => w.Current.Name == "Unsaved changes"), "cancel or discard confirmation");
                if (Windows().Any(w => w.Current.Name == "Unsaved changes")) Click("Yes", "Unsaved changes");
                Wait(() => !Windows().Any(w => w.Current.Name == window), "cancelled form closes");
            }
            return;
        }
        var button = Named(Window(window), name, ControlType.Button);
        if (BackgroundReview)
        {
            var handle = new IntPtr(button.Current.NativeWindowHandle);
            if (handle == IntPtr.Zero) throw new InvalidOperationException("Native background button has no window handle: " + name);
            PostMessage(handle, 0x00F5, IntPtr.Zero, IntPtr.Zero); // BM_CLICK to this isolated native control only.
            Thread.Sleep(150);
            return;
        }
        var action = Task.Run(() => ((InvokePattern)button.GetCurrentPattern(InvokePattern.Pattern)).Invoke());
        if (action.Wait(TimeSpan.FromSeconds(3))) action.GetAwaiter().GetResult(); // A modal may keep the provider invocation open.
        if (name == "OK" && window == "Choose a new filename")
        {
            Wait(() => !Windows().Any(w => w.Current.Name == window), "filename warning dismissed");
            Thread.Sleep(150);
        }
        if (name == "Cancel" && window != "Cooperative Ledger")
        {
            Thread.Sleep(80);
            if (Windows().Any(w => w.Current.Name == "Unsaved changes")) Click("Yes", "Unsaved changes");
        }
    }
    private static void Tab(string name)
    {
        Trace("Navigate to " + name);
        if (BackgroundReview && BackgroundAction("tab", "Cooperative Ledger", name)) return;
        ((SelectionItemPattern)Named(Window(), name, ControlType.TabItem).GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
    }
    private static void Status(string text) => Wait(() =>
    {
        var feedback = Window().FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, "AccessFeedback"));
        return (feedback ?? Id("StatusText")).Current.Name.Contains(text, StringComparison.Ordinal);
    }, "status " + text);
    private static void SelectRow(string grid, string text)
    {
        Trace($"Select {text} in {grid}");
        var row = Id(grid).FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.DataItem))
            .Cast<AutomationElement>().FirstOrDefault(r => r.Current.Name.Contains(text, StringComparison.Ordinal)
                || r.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, text)) != null);
        if (row is null) throw new InvalidOperationException("Row not found: " + text);
        ((SelectionItemPattern)row.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
    }
    private static void SaveDialog(string title, string filename) => FileDialog(title, filename, "Save");
    private static void FileDialog(string title, string filename, string action)
    {
        if (BackgroundReview) throw new InvalidOperationException("Native file entry is not driven in background review.");
        var dialog = Window(title);
        var edits = dialog.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit)).Cast<AutomationElement>().ToArray();
        File.WriteAllLines(Path.Combine(folder, "file-dialog-fields.txt"), edits.Select(e => $"id={e.Current.AutomationId}, name={e.Current.Name}"));
        var edit = edits.FirstOrDefault(e => e.Current.Name == "File name:") ?? edits.FirstOrDefault(e => e.Current.AutomationId == "1001");
        if (edit is null) throw new InvalidOperationException("File name input not found in " + title);
        SetForegroundWindow(new IntPtr(dialog.Current.NativeWindowHandle));
        edit.SetFocus();
        System.Windows.Forms.SendKeys.SendWait("^a");
        System.Windows.Forms.SendKeys.SendWait(Path.Combine(folder, filename));
        Wait(() => ((ValuePattern)edit.GetCurrentPattern(ValuePattern.Pattern)).Current.Value == Path.Combine(folder, filename), "file name entry");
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
    {
        if (BackgroundReview && BackgroundAction("set", "Change my password", name, value)) return;
        ((ValuePattern)Named(Window("Change my password"), name, ControlType.Edit).GetCurrentPattern(ValuePattern.Pattern)).SetValue(value);
    }
    private static bool BackgroundAction(string kind, string window, string target, string value = "", bool byId = false)
    {
        using var pipe = new System.IO.Pipes.NamedPipeClientStream(".", "ledger-review-capture-" + process.Id, System.IO.Pipes.PipeDirection.InOut);
        pipe.Connect(5000);
        using var writer = new StreamWriter(pipe, leaveOpen: true) { AutoFlush = true };
        using var reader = new StreamReader(pipe, leaveOpen: true);
        writer.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { Kind = kind, Window = window, Target = target, Value = value, ById = byId }));
        var result = reader.ReadLine();
        if (result == "native") return false;
        if (result != "done") throw new InvalidOperationException(result);
        return true;
    }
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
    private static void Pass(string message) { passed++; Console.WriteLine("PASS: " + message); Trace("Observed: " + message, true); }
    private static void Trace(string action, bool snapshot = false)
    {
        if (!Review) return;
        var label = (++step).ToString("D4");
        File.AppendAllText(Path.Combine(folder, "actions.txt"), $"{label} {DateTime.Now:HH:mm:ss.fff} {action}\n");
        if (!snapshot) return;
        try
        {
            Dump(); File.Copy(Path.Combine(folder, "tree.txt"), Path.Combine(folder, label + ".txt"));
            Capture(label);
        }
        catch (Exception error) { File.AppendAllText(Path.Combine(folder, "actions.txt"), "Capture unavailable: " + error.Message + "\n"); }
    }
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
                var value = !c.IsPassword && element.TryGetCurrentPattern(ValuePattern.Pattern, out var vp) ? ((ValuePattern)vp).Current.Value : "";
                var selected = element.TryGetCurrentPattern(SelectionItemPattern.Pattern, out var sp) && ((SelectionItemPattern)sp).Current.IsSelected;
                output.WriteLine($"{c.ControlType.ProgrammaticName} id={c.AutomationId} name={(c.IsPassword ? "[password]" : c.Name)} value={value} enabled={c.IsEnabled} selected={selected} focus={c.HasKeyboardFocus} offscreen={c.IsOffscreen}");
            }
        }
    }
    [DllImport("user32.dll", EntryPoint="SetForegroundWindow")] private static extern bool NativeSetForegroundWindow(IntPtr handle);
    [DllImport("user32.dll", EntryPoint="SetCursorPos")] private static extern bool NativeSetCursorPos(int x, int y);
    [DllImport("user32.dll", EntryPoint="mouse_event")] private static extern void NativeMouseEvent(uint flags, uint dx, uint dy, uint data, UIntPtr extra);
    private static bool SetForegroundWindow(IntPtr handle) => !BackgroundReview && NativeSetForegroundWindow(handle);
    private static bool SetCursorPos(int x, int y) => !BackgroundReview && NativeSetCursorPos(x, y);
    private static void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extra)
    { if (BackgroundReview) throw new InvalidOperationException("Mouse injection is disabled."); NativeMouseEvent(flags, dx, dy, data, extra); }
    [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] private static extern IntPtr GetThreadDesktop(uint thread);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] private static extern bool GetUserObjectInformation(IntPtr handle, int index, System.Text.StringBuilder text, int length, out int needed);
    private static void AssertIsolatedDesktop()
    {
        var name = new System.Text.StringBuilder(256);
        if (!GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()), 2, name, 512, out _) || !name.ToString().StartsWith("LedgerReview_", StringComparison.Ordinal))
            throw new InvalidOperationException("Background review refuses to run on the user's desktop.");
        Console.WriteLine("Background desktop verified: " + name + ". No global input injection.");
    }
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr handle, out Rect rect);
    [StructLayout(LayoutKind.Sequential)] private struct Rect { public int Left, Top, Right, Bottom; }
    private static void Capture(string name, string? window = null)
    {
        var handle = new IntPtr((window is null ? Windows().Last(w => w.Current.ControlType == ControlType.Window && w.TryGetCurrentPattern(WindowPattern.Pattern, out _)) : Window(window)).Current.NativeWindowHandle);
        if (BackgroundReview)
        {
            using var pipe = new System.IO.Pipes.NamedPipeClientStream(".", "ledger-review-capture-" + process.Id, System.IO.Pipes.PipeDirection.InOut);
            pipe.Connect(5000);
            using var writer = new StreamWriter(pipe, leaveOpen: true) { AutoFlush = true };
            using var reader = new StreamReader(pipe, leaveOpen: true);
            writer.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { Handle = handle.ToInt64(), Path = Path.Combine(folder, name + ".png") }));
            var result = reader.ReadLine();
            if (result == "rendered") return;
            if (result != "native") throw new InvalidOperationException(result);
        }
        Thread.Sleep(150); GetWindowRect(handle, out var r);
        using var bitmap = new Bitmap(r.Right - r.Left, r.Bottom - r.Top);
        using var graphics = Graphics.FromImage(bitmap);
        var dc = graphics.GetHdc();
        try { if (!PrintWindow(handle, dc, 2)) throw new InvalidOperationException("Window rendering failed."); }
        finally { graphics.ReleaseHdc(dc); }
        bitmap.Save(Path.Combine(folder, name + ".png"), ImageFormat.Png);
    }
}
