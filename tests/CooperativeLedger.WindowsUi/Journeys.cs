using System;
using System.IO;
using System.Linq;
using System.Windows.Automation;

namespace CooperativeLedger.WindowsUi;

internal static partial class Program
{
    private static void Journeys()
    {
        Launch(); Trace("A: empty first run", true);
        Fill("SocietyInput", "Workflow Demo Society"); Fill("UsernameInput", "admin");
        Fill("PasswordInput", AdminPassword); Fill("ConfirmPasswordInput", AdminPassword);
        Click("Create administrator"); Status("Society created");
        Tab("Membership dues"); Trace("C: no members or fee policy", true);
        Tab("Loans"); Trace("F: no members or loans", true);
        Tab("Members"); Fill("MemberIdInput", "0100"); Fill("MemberNameInput", "Meera Patel");
        Fill("JoiningDateInput", "1 January 2024"); Click("Save member"); Status("Member saved");
        SelectRow("MembersGrid", "0100"); Click("View details"); Trace("B/D: member with no posted history", true); Click("Close", "Member details");
        Tab("Membership dues"); Fill("PeriodDate", "1 January 2026"); Click("Add fee policy");
        FormFill("Fee policy", "Effective from", "1 January 2025"); FormFill("Fee policy", "Monthly fee in INR", "100");
        FormFill("Fee policy", "Yearly fee in INR", "1200"); Click("Save fee policy", "Fee policy"); DuesStatus("Fee policy saved");
        Click("Calculate charge"); Click("Post charge"); DuesStatus("Charge recorded");
        Fill("BalanceDate", "31 January 2026"); Click("Refresh balances"); SelectRow("DuesGrid", "0100");
        Tab("Backup and export"); Tab("Membership dues"); Trace("Resume dues: selected charge after leaving and returning", true);
        if (Updated) Check(((SelectionPattern)Id("DuesGrid").GetCurrentPattern(SelectionPattern.Pattern)).Current.GetSelection().Length == 1, "Dues selection survives leaving and returning");
        // Re-select explicitly so the baseline can continue even when selection was lost.
        if (!Updated) SelectRow("DuesGrid", "0100");
        Click("Record payment");
        FormFill("Dues payment", "Payment in INR", "40"); FormFill("Dues payment", "Payment date", "1 February 2026");
        FormFill("Dues payment", "Receipt or reference", "partial-40"); Click("Save payment", "Dues payment"); DuesStatus("Payment recorded");
        Trace("E: saved receipt after viewed balance date; inspect visible remaining balance", true);
        if (Updated) Check(Id("DuesStatus").Current.Name.Contains("Remaining INR 60.00", StringComparison.Ordinal), "Receipt completion shows the updated dated dues balance");
        Fill("BalanceDate", "2 February 2026"); Click("Refresh balances"); SelectRow("DuesGrid", "0100"); Click("Record payment");
        FormFill("Dues payment", "Payment in INR", "60.01"); FormFill("Dues payment", "Payment date", "2 February 2026");
        FormFill("Dues payment", "Receipt or reference", "finish-60"); Click("Save payment", "Dues payment");
        Trace("E: overpayment with entered date and reference retained", true);
        FormFill("Dues payment", "Payment in INR", "60"); Click("Save payment", "Dues payment"); DuesStatus("Payment recorded");
        Check(Query("SELECT SUM(amount_paise) FROM dues_payments") == "10000", "Corrected amount in same form settles the charge");
        Click("Year and past dues"); Trace("D: historical missing fees and unposted estimates", true); Click("Close", "Year and past dues");
        Tab("Members"); Fill("SearchInput", "Meera"); Click("Search"); SelectRow("MembersGrid", "0100");
        Click("Edit selected"); Fill("MemberNameInput", "Meera P. Patel"); Click("Save member"); Status("Member saved");
        Trace("B: search and selection after editing", true);
        if (Updated) Check(((ValuePattern)Id("SearchInput").GetCurrentPattern(ValuePattern.Pattern)).Current.Value == "Meera"
            && ((SelectionPattern)Id("MembersGrid").GetCurrentPattern(SelectionPattern.Pattern)).Current.GetSelection().Length == 1, "Member edit preserves search and selected member");
        Tab("Loans"); Click("Record disbursed loan");
        FormFill("Record disbursed loan", "Loan reference", "SETTLE-1"); FormFill("Record disbursed loan", "Original principal INR", "1000");
        FormFill("Record disbursed loan", "Approved annual rate %", "0"); FormFill("Record disbursed loan", "Approval date", "1 January 2026");
        FormFill("Record disbursed loan", "Disbursement date", "1 January 2026"); FormFill("Record disbursed loan", "First installment date", "1 February 2026");
        FormFill("Record disbursed loan", "Agreed installment INR", "100"); Click("Save loan", "Record disbursed loan");
        Wait(() => Id("LoanStatus").Current.Name.Contains("Loan recorded", StringComparison.Ordinal), "loan recorded");
        SelectRow("LoansGrid", "SETTLE-1"); Click("Open loan ledger"); Click("Enable approved monthly policy", "Loan ledger");
        FormFill("Loan ledger", "Loan balances as of", "1 January 2026"); Click("Refresh loan balances", "Loan ledger");
        Click("Record loan payment", "Loan ledger"); Trace("G: payment identity and date-order guidance", true);
        if (Updated) Check(Window("Loan payment").FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text)).Cast<AutomationElement>()
            .Any(e => e.Current.Name.Contains("SETTLE-1", StringComparison.Ordinal) && e.Current.Name.Contains("Meera", StringComparison.Ordinal)), "Payment dialog names the loan and member");
        FormFill("Loan payment", "Receipt date", "1 February 2026"); FormFill("Loan payment", "Payment INR", "1001");
        FormFill("Loan payment", "Receipt reference", "settlement"); Click("Save loan payment", "Loan payment"); Trace("G: invalid total retains form", true);
        FormFill("Loan payment", "Payment INR", "1000"); Click("Save loan payment", "Loan payment");
        Wait(() => Find(Window("Loan ledger"), new PropertyCondition(AutomationElement.AutomationIdProperty, "LoanLedgerStatus")).Current.Name.Contains("Payment recorded", StringComparison.Ordinal), "settlement saved");
        Trace("G: settlement saved after viewed balance date", true);
        if (Updated) Check(Find(Window("Loan ledger"), new PropertyCondition(AutomationElement.AutomationIdProperty, "LoanTotals")).Current.Name.Contains("principal INR 0.00", StringComparison.Ordinal), "Saved settlement immediately shows zero principal");
        FormFill("Loan ledger", "Loan balances as of", "2 February 2026"); Click("Refresh loan balances", "Loan ledger"); Trace("H: settled loan", true);
        Click("Close", "Loan ledger"); Trace("F: selected loan after returning", true);
        Tab("Accounts"); Fill("StaffUsernameInput", "operator"); Fill("StaffPasswordInput", StaffPassword); Fill("StaffConfirmInput", StaffPassword);
        Click("Create staff account"); Status("Staff account created"); Click("Sign out"); Trace("A: sign-in and password recovery guidance", true);
        SignIn("operator", StaffPassword); Tab("Membership dues"); Fill("PeriodDate", "1 January 2024"); Trace("C: staff missing historical policy", true);
        Tab("Backup and export"); Trace("I: staff restore restriction", true);
        if (Updated) UpdatedEdges();
        // A completed demo can be reopened independently using its isolated data directory.
        File.WriteAllText(Path.Combine(folder, "demo.txt"), "Synthetic accounts only. admin / " + AdminPassword + "\noperator / " + StaffPassword);
        CloseApp(); Console.WriteLine("PASS: supplemental workflow journeys completed.");
    }
    private static void UpdatedEdges()
    {
        Tab("Accounts"); Click("Change my password");
        PasswordDialog("Current password", "incorrect-current"); PasswordDialog("New password", StaffPassword); PasswordDialog("Confirm new password", StaffPassword);
        Click("Change password", "Change my password");
        Check(Windows().Any(w => w.Current.Name == "Change my password"), "Wrong current password keeps the change form open");
        Trace("A: correct the current password without re-entering the new password", true);
        PasswordDialog("Current password", StaffPassword); Click("Change password", "Change my password"); Status("Password changed");
        Trace("Keyboard sign-in: focus username, type operator, Tab to password, type redacted password, Enter");
        Id("UsernameInput").SetFocus(); System.Windows.Forms.SendKeys.SendWait("^aoperator{TAB}" + StaffPassword + "{ENTER}"); Status("Signed in.");
        Check(Id("Workspace").Current.IsEnabled, "Keyboard sign-in completes with Enter");
        Tab("Members"); Id("SearchInput").SetFocus(); System.Windows.Forms.SendKeys.SendWait("^aMeera{ENTER}"); Status("Register refreshed");
        Id("MembersGrid").SetFocus(); System.Windows.Forms.SendKeys.SendWait("{DOWN}");
        var keyboardSelected = ((SelectionPattern)Id("MembersGrid").GetCurrentPattern(SelectionPattern.Pattern)).Current.GetSelection().Length == 1;
        Trace("Keyboard Down selected a member = " + keyboardSelected, true);
        if (Round2) Check(keyboardSelected, "Keyboard Down selects the first search result without a pointer");
        if (!keyboardSelected) SelectRow("MembersGrid", "0100");
        Id("MembersGrid").SetFocus(); System.Windows.Forms.SendKeys.SendWait("{ENTER}");
        Check(Window("Member details") != null, "Enter opens the selected member after keyboard search");
        System.Windows.Forms.SendKeys.SendWait("{ESC}");
        Check(!Windows().Any(w => w.Current.Name == "Member details"), "Escape returns from member details");
        Tab("Loans"); Click("Record disbursed loan"); FormFill("Record disbursed loan", "Loan reference", "keep-this-draft");
        Trace("F: Escape on an edited form, then No to retain the draft", true);
        System.Windows.Forms.SendKeys.SendWait("{ESC}"); Click("No", "Unsaved changes");
        Check(Windows().Any(w => w.Current.Name == "Record disbursed loan"), "Declining discard keeps the loan form open");
        Click("Cancel", "Record disbursed loan");
        // Exercise date typing separately from automation SetValue and record actual behavior.
        Tab("Membership dues"); Fill("PeriodDate", "1 March 2026"); Click("Post charge"); DuesStatus("Charge recorded"); SelectRow("DuesGrid", "0100");
        // Select the unpaid March row rather than the earlier fully paid row.
        var march = Id("DuesGrid").FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.DataItem)).Cast<AutomationElement>()
            .First(r => r.Current.Name.Contains("2026-03-01", StringComparison.Ordinal) || r.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text)).Cast<AutomationElement>().Any(t => t.Current.Name.Contains("01 Mar 2026", StringComparison.Ordinal)));
        ((SelectionItemPattern)march.GetCurrentPattern(SelectionItemPattern.Pattern)).Select(); Click("Record payment");
        FormFill("Dues payment", "Payment in INR", "10"); FormFill("Dues payment", "Receipt or reference", "invalid-date-probe");
        var date = Window("Dues payment").FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, "Payment date")).Cast<AutomationElement>().First(e => e.TryGetCurrentPattern(ValuePattern.Pattern, out _));
        date.SetFocus(); System.Windows.Forms.SendKeys.SendWait("^a31 February 2026{TAB}"); Trace("Typed impossible date and left date field", true);
        Click("Save payment", "Dues payment");
        var stillOpen = Windows().Any(w => w.Current.Name == "Dues payment");
        Trace("Invalid date result: form remains open = " + stillOpen + "; persisted probe receipts = " + Query("SELECT COUNT(*) FROM dues_payments WHERE reference='invalid-date-probe'"), true);
        if (Round2)
        {
            Check(stillOpen && Query("SELECT COUNT(*) FROM dues_payments WHERE reference='invalid-date-probe'") == "0", "Impossible typed receipt date cannot save under the previous date");
            Check(Find(Window("Dues payment"), new PropertyCondition(AutomationElement.AutomationIdProperty, "FormError")).Current.Name.Contains("not a valid date", StringComparison.Ordinal), "Invalid date gives an inline correction instruction");
            if (Round4) Check(date.FindFirst(TreeScope.Subtree, new PropertyCondition(AutomationElement.HasKeyboardFocusProperty, true)) != null, "Invalid dues date keeps focus in the date field");
            FormFill("Dues payment", "Payment date", "2 March 2026"); Click("Save payment", "Dues payment"); DuesStatus("Payment recorded");
            Check(Query("SELECT received_on FROM dues_payments WHERE reference='invalid-date-probe'") == "2026-03-02", "Correcting only the date saves the retained amount and reference on the chosen date");
            Tab("Membership dues"); Click("Membership dates"); FormFill("Membership dates", "Membership start", "1 January 2023");
            Click("Save membership", "Membership dates"); Trace("Membership dates reject a start before joining without losing the form", true);
            Click("Cancel", "Membership dates");
            AdditionalExceptions();
        }
        else if (stillOpen) Click("Cancel", "Dues payment");
    }
    private static void AdditionalExceptions()
    {
        Tab("Loans"); Click("Record disbursed loan");
        FormFill("Record disbursed loan", "Loan reference", "SETTLE-1"); FormFill("Record disbursed loan", "Original principal INR", "1000");
        FormFill("Record disbursed loan", "Approved annual rate %", "0"); FormFill("Record disbursed loan", "Approval date", "1 January 2026");
        FormFill("Record disbursed loan", "Disbursement date", "1 January 2026"); FormFill("Record disbursed loan", "First installment date", "1 February 2026");
        FormFill("Record disbursed loan", "Agreed installment INR", "100"); Click("Save loan", "Record disbursed loan");
        Check(Find(Window("Record disbursed loan"), new PropertyCondition(AutomationElement.AutomationIdProperty, "FormError")).Current.Name.Contains("already in use", StringComparison.Ordinal), "Duplicate reference leaves approved terms in the form");
        FormFill("Record disbursed loan", "Loan reference", "STAFF-2");
        var optionalDate = Window("Record disbursed loan").FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, "First installment date")).Cast<AutomationElement>().First(e => e.TryGetCurrentPattern(ValuePattern.Pattern, out _));
        optionalDate.SetFocus(); System.Windows.Forms.SendKeys.SendWait("^a31 February 2026{TAB}"); Click("Save loan", "Record disbursed loan");
        Check(Find(Window("Record disbursed loan"), new PropertyCondition(AutomationElement.AutomationIdProperty, "FormError")).Current.Name.Contains("not a valid date", StringComparison.Ordinal), "Invalid optional installment date blocks saving approved terms");
        if (Round4) Check(Window("Record disbursed loan").FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text)).Cast<AutomationElement>()
            .Any(e => e.Current.Name.Contains("First installment invalid date", StringComparison.Ordinal)), "Loan review summary marks the invalid date instead of showing the previous valid date");
        optionalDate.SetFocus(); System.Windows.Forms.SendKeys.SendWait("^a1 February 2026{TAB}"); Click("Save loan", "Record disbursed loan");
        Wait(() => Id("LoanStatus").Current.Name.Contains("Loan recorded", StringComparison.Ordinal), "second loan saved");
        Click("Open loan ledger");
        Check(Window("Loan ledger").FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, "Enable approved monthly policy")) == null
            && !Find(Window("Loan ledger"), new PropertyCondition(AutomationElement.AutomationIdProperty, "PaymentButton")).Current.IsEnabled, "Staff sees why an eligible but unconfigured loan cannot accept payments");
        Click("Close", "Loan ledger"); Click("Sign out"); SignIn("admin", AdminPassword);
        Tab("Membership dues"); Click("Add fee policy"); FormFill("Fee policy", "Monthly fee in INR", "999");
        Click("Cancel", "Fee policy");
        Check(Query("SELECT COUNT(*) FROM fee_policies") == "1", "Cancelling an edited fee policy leaves its history unchanged");
        Tab("Loans"); SelectRow("LoansGrid", "STAFF-2"); Click("Open loan ledger"); Click("Enable approved monthly policy", "Loan ledger");
        Click("Record loan payment", "Loan ledger"); FormFill("Loan payment", "Receipt date", "10 February 2026");
        FormFill("Loan payment", "Payment INR", "100"); FormFill("Loan payment", "Receipt reference", "first-100"); Click("Save loan payment", "Loan payment");
        Click("Post monthly interest", "Loan ledger"); FormFill("Post loan interest", "Close through month end", "28 February 2026"); Click("Post interest", "Post loan interest");
        Wait(() => !Windows().Any(w => w.Current.Name == "Post loan interest"), "interest posting completed");
        var posted = Query("SELECT COUNT(*) FROM loan_entries");
        Click("Post monthly interest", "Loan ledger"); FormFill("Post loan interest", "Close through month end", "28 February 2026"); Click("Post interest", "Post loan interest");
        Wait(() => !Windows().Any(w => w.Current.Name == "Post loan interest"), "repeated interest posting completed");
        Trace("Month close row counts: first " + posted + ", repeated " + Query("SELECT COUNT(*) FROM loan_entries"), true);
        Check(Query("SELECT COUNT(*) FROM loan_entries") == posted, "Repeating explicit month close preserves posted history");
        Click("Record loan payment", "Loan ledger"); FormFill("Loan payment", "Receipt date", "20 February 2026");
        FormFill("Loan payment", "Payment INR", "50"); FormFill("Loan payment", "Receipt reference", "date-corrected"); Click("Save loan payment", "Loan payment");
        Trace("Closed-month receipt rejected with amount and reference retained", true);
        if (Round4)
        {
            var receiptDate = Window("Loan payment").FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, "Receipt date")).Cast<AutomationElement>().First(e => e.TryGetCurrentPattern(ValuePattern.Pattern, out _));
            Check(receiptDate.FindFirst(TreeScope.Subtree, new PropertyCondition(AutomationElement.HasKeyboardFocusProperty, true)) != null, "Closed-month rejection focuses the receipt date for correction");
        }
        FormFill("Loan payment", "Receipt date", "2 March 2026"); Click("Save loan payment", "Loan payment");
        Wait(() => !Windows().Any(w => w.Current.Name == "Loan payment"), "corrected receipt completed");
        Check(Query("SELECT COUNT(*) FROM loan_entries WHERE json_extract(payload,'$.Reference')='date-corrected'") == "1", "Correcting the closed-month date in place saves exactly one receipt");
        Click("Close", "Loan ledger");
        Tab("Members"); Click("New member"); Fill("MemberIdInput", "0200"); Fill("MemberNameInput", "Ravi Kumar"); Click("Save member"); Status("Member saved");
        Fill("SearchInput", "Meera"); Click("Search"); SelectRow("MembersGrid", "0100"); Click("View details");
        FormFill("Member details", "Member balances as of", "2 March 2026"); Click("Refresh member details", "Member details"); Click("Close", "Member details");
        Tab("Backup and export"); Tab("Members");
        Check(((ValuePattern)Id("SearchInput").GetCurrentPattern(ValuePattern.Pattern)).Current.Value == "Meera"
            && ((SelectionPattern)Id("MembersGrid").GetCurrentPattern(SelectionPattern.Pattern)).Current.GetSelection().Single().Current.Name.Contains("0100", StringComparison.Ordinal), "Multi-member register retains search and selection after navigating elsewhere");
        Click("View details");
        var dateField = Window("Member details").FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, "Member balances as of")).Cast<AutomationElement>().First(e => e.TryGetCurrentPattern(ValuePattern.Pattern, out _));
        Check(((ValuePattern)dateField.GetCurrentPattern(ValuePattern.Pattern)).Current.Value.Contains("02/03/2026", StringComparison.Ordinal), "Reopened member details preserve the chosen balance date");
        Click("Close", "Member details"); Tab("Loans"); Fill("LoanSearch", "STAFF-2"); Click("Search loans"); SelectRow("LoansGrid", "STAFF-2");
        Click("Open loan ledger"); FormFill("Loan ledger", "Loan balances as of", "15 March 2026"); Click("Refresh loan balances", "Loan ledger"); Click("Close", "Loan ledger");
        Tab("Members"); Tab("Loans");
        Check(((ValuePattern)Id("LoanSearch").GetCurrentPattern(ValuePattern.Pattern)).Current.Value == "STAFF-2"
            && ((SelectionPattern)Id("LoansGrid").GetCurrentPattern(SelectionPattern.Pattern)).Current.GetSelection().Length == 1, "Loan search and selection survive leaving and returning");
    }
}
