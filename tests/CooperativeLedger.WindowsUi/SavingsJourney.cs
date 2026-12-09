using System;
using System.Linq;
using System.Windows.Automation;

namespace CooperativeLedger.WindowsUi;

internal static partial class Program
{
    private static void SavingsJourney()
    {
        Launch(); Fill("SocietyInput", "Synthetic Savings Society"); Fill("UsernameInput", "admin");
        Fill("PasswordInput", AdminPassword); Fill("ConfirmPasswordInput", AdminPassword); Click("Create administrator"); Status("Society created");
        Tab("Savings");
        Click("Society savings policies");
        Check(Query("SELECT COUNT(*) FROM members") == "0", "Global savings policies are accessible before any members exist");
        Click("Create savings policy","Society savings policies");
        FormFill("Create savings policy","Policy name","Monthly savings"); FormFill("Create savings policy","Effective month, choose day 1","1 January 2026");
        Click("Save savings policy","Create savings policy");
        Check(FormError("Create savings policy").Contains("due day"), "A policy requires an explicitly configured due day");
        FormFill("Create savings policy","Due day","10"); Click("Save savings policy","Create savings policy");
        Wait(()=>Find(Window("Society savings policies"),new PropertyCondition(AutomationElement.AutomationIdProperty,"PolicyStatus")).Current.Name.Contains("Savings policy saved"),"global policy saved");
        Capture("global-savings-policy"); Click("Close","Society savings policies");
        Check(Query("SELECT json_extract(payload,'$.Policy.MonthlyPaise') FROM savings_entries WHERE json_extract(payload,'$.Policy.Id') IS NOT NULL") == "20000", "Initial monthly contribution is INR 200");
        Check(Query("SELECT json_extract(payload,'$.Policy.AnnualRatePercent') FROM savings_entries WHERE json_extract(payload,'$.Policy.Id') IS NOT NULL") == "4", "Initial savings rate is four percent annually");
        Tab("Members"); Fill("MemberIdInput", "0001"); Fill("MemberNameInput", "Sample Savings Member"); Fill("JoiningDateInput", "1 January 2025");
        Click("Save member"); Status("Member saved");
        Check(Query("SELECT frequency FROM members") == "Yearly", "New membership is yearly");
        Tab("Savings");
        Check(Id("OpenSavingsButton").Current.IsEnabled, "Member without savings is prompted to open an account");
        Click("Open savings account"); FormFill("Open savings account","Account opening date","1 January 2026"); Click("Open account","Open savings account"); SavingsStatus("Savings account opened");
        Check(Id("DepositSavingsButton").Current.IsEnabled, "Opening an account enables deposits");
        Click("Assign savings policy"); FormFill("Assign savings policy","First contribution month, choose day 1","1 January 2026");
        Click("Assign policy","Assign savings policy");
        Check(FormError("Assign savings policy").Contains("Choose an available"),"Assignment requires choosing an available global policy explicitly");
        FormChoice("Assign savings policy","Available savings policies",0); Capture("assign-global-policy");
        Click("Assign policy","Assign savings policy"); SavingsStatus("Savings policy assigned");
        Check(Id("SavingsPolicyText").Current.Name.Contains("Assigned policy: Monthly savings"),"Member account names its assigned global policy");
        void Deposit(string date,string amount)
        {
            Click("Record deposit"); FormFill("Savings deposit","Transaction date",date); FormFill("Savings deposit","Amount INR",amount);
            FormFill("Savings deposit","Receipt reference","Synthetic receipt " + amount); Click("Save deposit","Savings deposit"); SavingsStatus("Deposit recorded");
        }
        void AsOf(string date) { Fill("SavingsDate",date); Click("Refresh savings"); SavingsStatus("Savings refreshed"); }
        Deposit("10 January 2026","100"); AsOf("1 February 2026");
        Check(Id("SavingsTotals").Current.Name.Contains("balance INR 100.00") && Id("SavingsTotals").Current.Name.Contains("pending contributions INR 300.00"), "Missed and partial monthly amounts carry forward");
        Deposit("10 February 2026","500"); AsOf("10 February 2026");
        Check(Id("SavingsTotals").Current.Name.Contains("balance INR 600.00") && Id("SavingsTotals").Current.Name.Contains("prepaid future months INR 200.00"), "Catch-up deposit prepays March after clearing arrears");
        Click("Record withdrawal"); FormFill("Savings withdrawal","Transaction date","11 February 2026"); FormFill("Savings withdrawal","Amount INR","601"); Click("Save withdrawal","Savings withdrawal");
        Check(FormError("Savings withdrawal").Contains("exceeds"), "Withdrawal above available funds is rejected");
        FormFill("Savings withdrawal","Amount INR","150"); Click("Save withdrawal","Savings withdrawal"); SavingsStatus("Withdrawal recorded"); AsOf("11 February 2026");
        Check(Id("SavingsTotals").Current.Name.Contains("balance INR 450.00") && Id("SavingsTotals").Current.Name.Contains("pending contributions INR 0.00"), "Withdrawal leaves INR 450 without reopening fulfilled contributions");
        SavingsTab("Monthly contributions");
        Check(((GridPattern)Id("SavingsContributions").GetCurrentPattern(GridPattern.Pattern)).Current.RowCount == 3, "Contribution history includes January, February and prepaid March");
        Capture("savings-contributions");
        SavingsTab("Transactions");
        Check(((GridPattern)Id("SavingsTransactions").GetCurrentPattern(GridPattern.Pattern)).Current.RowCount == 3, "All three savings transactions are visible");
        SelectRow("SavingsTransactions","Synthetic receipt 500");
        Check(Id("SavingsAllocationText").Current.Name.Contains("Jan 2026: INR 100.00") && Id("SavingsAllocationText").Current.Name.Contains("Mar 2026: INR 200.00"), "Deposit details explain oldest-first and future allocations");
        Capture("savings-transactions");
        Click("Record deposit"); FormFill("Savings deposit","Transaction date","31 February 2026"); FormFill("Savings deposit","Amount INR","10"); Click("Save deposit","Savings deposit");
        Check(FormError("Savings deposit").Contains("valid date"), "Invalid typed date cannot reuse a previous savings date");
        FormFill("Savings deposit","Transaction date","9 February 2026"); Click("Save deposit","Savings deposit");
        Check(FormError("Savings deposit").Contains("date order"), "Backdated savings receipt is rejected with explanation");
        Click("Cancel","Savings deposit");
        AsOf("31 January 2026"); Check(Id("SavingsTotals").Current.Name.Contains("balance INR 100.00"), "Historical savings balance excludes later transactions");
        Tab("Members"); SelectRow("MembersGrid","0001"); Click("View details");
        ((SelectionItemPattern)Named(Window("Member details"),"Savings",ControlType.TabItem).GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
        Check(Find(Window("Member details"),new PropertyCondition(AutomationElement.AutomationIdProperty,"MemberSavingsSummary")).Current.Name.Contains("450.00"), "Member overview shows savings alongside dues and loans");
        Click("Open savings account ledger","Member details"); Check(Id("SavingsHeading").Current.Name.Contains("0001"), "Member overview opens the correct savings account");
        Tab("Members"); Fill("MemberIdInput","0002"); Fill("MemberNameInput","Second Savings Member"); Fill("JoiningDateInput","1 January 2025"); Click("Save member"); Status("Member saved");
        Tab("Savings"); Fill("SavingsSearch","0002"); Click("Open savings account");
        FormFill("Open savings account","Account opening date","1 January 2026"); Click("Open account","Open savings account"); SavingsStatus("Savings account opened");
        Click("Assign savings policy"); FormChoice("Assign savings policy","Available savings policies",0);
        FormFill("Assign savings policy","First contribution month, choose day 1","1 February 2026"); Click("Assign policy","Assign savings policy"); SavingsStatus("Savings policy assigned");
        Check(Query("SELECT COUNT(*) FROM savings_entries WHERE json_extract(payload,'$.Policy.Id') IS NOT NULL") == "1"
            && Query("SELECT COUNT(*) FROM savings_entries WHERE json_extract(payload,'$.Enrollment.Id') IS NOT NULL") == "2"
            && Query("SELECT COUNT(DISTINCT json_extract(payload,'$.Enrollment.SchemeId')) FROM savings_entries") == "1", "Two members attach to the same policy without duplicating it");
        Check(Id("SavingsTotals").Current.Name.Contains("balance INR 0.00"),"Members sharing a policy retain separate savings balances");
        Fill("SavingsSearch","0001"); AsOf("11 February 2026");
        if (!BackgroundReview)
        {
        Tab("Backup and export"); Click("Back up now"); SaveDialog("Save a complete backup","savings.sqlite"); Status("Backup saved");
        Click("Export all to Excel"); SaveDialog("Export all to Excel","savings.xlsx"); Status("Excel export saved");
        Check(System.IO.File.Exists(System.IO.Path.Combine(folder,"savings.xlsx")), "Savings export saved through native dialog");
        }
        else Console.WriteLine("UNTESTED: Native backup/export dialogs in background mode.");
        CloseApp(); Launch(); SignIn("admin",AdminPassword); Tab("Savings"); AsOf("11 February 2026");
        Check(Id("SavingsTotals").Current.Name.Contains("450.00"), "Savings balance survives application restart");
        Check(Query("SELECT COUNT(*) FROM savings_entries WHERE json_extract(payload,'$.Transaction.Id') IS NOT NULL") == "3", "Rejected and cancelled forms did not create transactions");
        Console.WriteLine($"PASS: {passed} real savings Windows UI checks.");
    }
    private static void SavingsStatus(string text) => Wait(()=>Id("SavingsStatus").Current.Name.Contains(text,StringComparison.Ordinal),"savings status " + text);
    private static void SavingsTab(string name) => ((SelectionItemPattern)Named(Id("SavingsTabs"),name,ControlType.TabItem).GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
    private static string FormError(string title) => Find(Window(title),new PropertyCondition(AutomationElement.AutomationIdProperty,"FormError")).Current.Name;
}
