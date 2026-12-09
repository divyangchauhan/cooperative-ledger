using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Automation;
using CooperativeLedger.Application;
using CooperativeLedger.Domain;
using CooperativeLedger.Infrastructure;

namespace CooperativeLedger.WindowsUi;

internal static partial class Program
{
    // Each invocation owns a fresh data directory. Seeding happens only while its app is closed.
    private static void VisualReview()
    {
        void Shot(string name) { Thread.Sleep(150); Dump(); File.Copy(Path.Combine(folder, "tree.txt"), Path.Combine(folder, name + ".txt"), true); Capture(name); }
        void Compact(string title = "Cooperative Ledger")
        {
            var w = Window(title);
            var scale = w.Current.BoundingRectangle.Width / (title == "Member details" ? 1120 : 1180);
            ((TransformPattern)w.GetCurrentPattern(TransformPattern.Pattern)).Resize(980 * scale, 660 * scale);
            Thread.Sleep(250);
        }
        void Scroll(string id, double position)
        {
            var e = Id(id);
            if (!e.TryGetCurrentPattern(ScrollPattern.Pattern, out var pattern))
                e = e.FindAll(TreeScope.Descendants, Condition.TrueCondition).Cast<AutomationElement>().First(x => x.TryGetCurrentPattern(ScrollPattern.Pattern, out _));
            var scroll = (ScrollPattern)e.GetCurrentPattern(ScrollPattern.Pattern);
            if (scroll.Current.VerticallyScrollable) scroll.SetScrollPercent(ScrollPattern.NoScroll, position);
            Thread.Sleep(150);
        }
        Launch(); Shot("v01-setup"); Click("Create administrator"); Shot("v02-setup-validation");
        Fill("SocietyInput", "Synthetic review society"); Fill("UsernameInput", "admin");
        Fill("PasswordInput", AdminPassword); Fill("ConfirmPasswordInput", AdminPassword);
        Click("Create administrator"); Status("Society created"); Shot("v03-members-empty");
        Tab("Membership dues"); Shot("v04-dues-empty"); Tab("Loans"); Shot("v05-loans-empty");
        Tab("Savings"); Shot("v06-savings-empty");
        Click("Sign out"); Shot("v07-sign-in"); Fill("UsernameInput", "admin"); Fill("PasswordInput", "incorrect"); Click("Sign in"); Status("incorrect"); Shot("v08-sign-in-error");
        CloseApp();
        var ledger = new LedgerApplication(new SqliteLedgerStore(Path.Combine(folder, "data", "ledger.sqlite")), new ExcelLedgerExporter());
        var session = ledger.SignIn("admin", AdminPassword);
        var start = new DateOnly(2024, 1, 1);
        var longName = "Asha Synthetic Chandrasekharan Narayanaswamy Deshmukh Housing Cooperative Member With A Long Registered Name";
        var member = ledger.SaveMember(session, null, "000012-SYNTHETIC-LONG-MEMBER-IDENTIFIER-000012", longName, start,
            membership: new(start, null, MembershipFrequency.Monthly, BillingBasis.Calendar));
        for (var i = 1; i <= 30; i++) ledger.SaveMember(session, null, "TEST-" + i.ToString("D4"), "Synthetic member " + i.ToString("D2"), start);
        ledger.AddFeePolicy(session, start, 100, 1200, 1, JoiningChargeMode.FullPeriod);
        var charge = ledger.GenerateDues(session, member.Id, new(2026, 1, 1));
        ledger.RecordDuesPayment(session, Guid.NewGuid(), charge.Id, new(2026, 1, 10), 40, "Synthetic partial receipt");
        var loan = ledger.RecordLoan(session, Guid.NewGuid(), member.Id, "LONG-LOAN-REFERENCE-SYNTHETIC-000001", 100000, 12, new(2026, 1, 1), new(2026, 1, 1), LoanFrequency.Monthly,
            firstInstallmentOn: new(2026, 2, 1), agreedInstallment: 5000, notes: string.Join(" ", Enumerable.Repeat("Synthetic approved loan terms for testing long notes.", 20)));
        ledger.EnableMonthlyLoan(session, loan.Id);
        for (var i = 1; i <= 12; i++) ledger.RecordLoan(session, Guid.NewGuid(), member.Id, "SYNTHETIC-" + i.ToString("D3"), 1000, 0, start, start, LoanFrequency.Yearly);
        ledger.CreateStaff(session, "operator", StaffPassword);
        Launch(); SignIn("admin", AdminPassword); Compact(); Shot("v09-members-long-compact");
        Scroll("MembersGrid", 100); Shot("v10-members-scrolled"); Fill("SearchInput", "no-such-member"); Click("Search"); Shot("v11-members-search-empty");
        Fill("SearchInput", "000012"); Click("Search"); SelectRow("MembersGrid", "000012"); Click("View details"); Compact("Member details"); Shot("v12-details-dues-compact");
        ((SelectionItemPattern)Named(Window("Member details"), "Loans", ControlType.TabItem).GetCurrentPattern(SelectionItemPattern.Pattern)).Select(); Shot("v13-details-loans-compact");
        ((SelectionItemPattern)Named(Window("Member details"), "Savings", ControlType.TabItem).GetCurrentPattern(SelectionItemPattern.Pattern)).Select(); Shot("v14-details-savings-empty"); Click("Close", "Member details");
        Tab("Membership dues"); Fill("MemberSearch", "000012"); Shot("v15-dues-compact");
        Fill("PeriodDate", "1 January 2026"); Scroll("WorkspaceScroll", 100); Shot("v16-dues-receipt-scrolled");
        var review = Window().FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, "PaymentReview"));
        if (review is not null)
        {
            var bounds = review.Current.BoundingRectangle;
            Check(!review.Current.IsOffscreen && bounds.Top >= Window().Current.BoundingRectangle.Top
                && bounds.Bottom <= Window().Current.BoundingRectangle.Bottom
                && review.Current.Name.Contains("000012-SYNTHETIC") && review.Current.Name.Contains("01 Jan 2026"),
                "Scrolled receipt keeps member ID and exact billing period visible beside posting action");
        }
        Fill("PaymentAmount", "60.01"); Click("Record payment"); Shot("v17-dues-overpayment");
        Fill("PaymentAmount", "60"); Fill("PaymentDate", "31 February 2026"); Click("Record payment"); Shot("v18-dues-invalid-date");
        Check(Query("SELECT COUNT(*) FROM dues_payments") == "1", "Visual journey invalid dues entries create no receipt");
        Fill("PaymentDate", "2 February 2026"); Fill("PaymentReference", "synthetic-corrected-date"); Click("Record payment"); DuesStatus("Payment recorded"); Shot("v19-dues-payment-saved");
        Check(Query("SELECT SUM(amount_paise) FROM dues_payments") == "10000", "Visual journey corrected receipt settles exact charge");
        Tab("Loans"); Shot("v20-loans-long-compact"); Scroll("LoansGrid", 100); Shot("v21-loans-scrolled");
        Fill("LoanSearch", "LONG-LOAN"); Click("Open loan LONG-LOAN-REFERENCE-SYNTHETIC-000001"); Shot("v22-loan-detail-compact"); Scroll("DetailScroll", 100); Shot("v23-loan-detail-actions");
        Click("Record payment"); Shot("v24-loan-receipt"); FormFill("Loan payment", "Payment INR", "1000000"); FormFill("Loan payment", "Receipt date", "10 February 2026"); Click("Save loan payment", "Loan payment"); Shot("v25-loan-receipt-error"); Click("Cancel", "Loan payment");
        Click("Post monthly interest"); Shot("v26-interest-closing");
        var confirmation = Window("Post loan interest").FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.CheckBox));
        if (confirmation is not null)
        {
            var before = Query("SELECT COUNT(*) FROM loan_entries");
            Click("Post interest", "Post loan interest"); Shot("v33-interest-date-required");
            Check(Query("SELECT COUNT(*) FROM loan_entries") == before && FormError("Post loan interest").Contains("valid date"), "Interest closing requires an explicitly chosen date");
            FormFill("Post loan interest", "Close through month end", "28 February 2026");
            Click("Post interest", "Post loan interest"); Shot("v34-interest-confirmation-required");
            Check(Query("SELECT COUNT(*) FROM loan_entries") == before && FormError("Post loan interest").Contains("Confirm"), "Interest closing requires receipt completeness confirmation");
            ConfirmInterestReceipts(); FormFill("Post loan interest", "Close through month end", "31 March 2026");
            Check(((TogglePattern)confirmation.GetCurrentPattern(TogglePattern.Pattern)).Current.ToggleState == ToggleState.Off, "Changing the closing month clears receipt confirmation");
        }
        else FormFill("Post loan interest", "Close through month end", "31 March 2026");
        ConfirmInterestReceipts(); Click("Post interest", "Post loan interest");
        Wait(() => !Windows().Any(w => w.Current.Name == "Post loan interest"), "visual month close");
        var count = Query("SELECT COUNT(*) FROM loan_entries");
        Click("Record payment"); FormFill("Loan payment", "Payment INR", "100"); FormFill("Loan payment", "Receipt date", "20 March 2026"); Click("Save loan payment", "Loan payment"); Shot("v27-closed-month-error");
        Check(Query("SELECT COUNT(*) FROM loan_entries") == count, "Genuine closed-month receipt remains unposted with its actual date"); Click("Cancel", "Loan payment");
        ((SelectionItemPattern)Named(Id("LoanTabs"), "Posted history", ControlType.TabItem).GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
        Scroll("DetailScroll", 100); Shot("v31-loan-history-scrolled");
        ((SelectionItemPattern)Named(Id("LoanTabs"), "Loan terms", ControlType.TabItem).GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
        Scroll("DetailScroll", 100); Shot("v32-loan-terms-long-notes");
        Tab("Backup and export"); Shot("v28-backup-compact");
        Tab("Accounts"); Shot("v29-accounts-compact");
        Click("Sign out"); SignIn("operator", StaffPassword); Tab("Backup and export"); Shot("v30-backup-staff");
        CloseApp(); Console.WriteLine($"PASS: {passed} visual journey checks and {Directory.GetFiles(folder, "v*.png").Length} named Windows captures.");
    }
}
