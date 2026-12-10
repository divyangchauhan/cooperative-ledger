using System;
using System.IO;
using System.Linq;
using System.Windows.Automation;
using ClosedXML.Excel;
using CooperativeLedger.Application;
using CooperativeLedger.Domain;
using CooperativeLedger.Infrastructure;

namespace CooperativeLedger.WindowsUi;

internal static partial class Program
{
    private static void SimpleExcelJourney()
    {
        var db = new SqliteLedgerStore(Path.Combine(folder, "data", "ledger.sqlite"));
        var ledger = new LedgerApplication(db, new ExcelLedgerExporter()); ledger.Setup("Synthetic import society", "admin", AdminPassword);
        var session = ledger.SignIn("admin", AdminPassword);
        ledger.SaveSavingsPolicy(session, null, "Monthly savings", new(2026, 1, 1), 200, 10, 4);
        var file = Path.Combine(folder, "simple.xlsx"); ledger.SaveSimpleExcelTemplate(session, file);
        using (var b = new XLWorkbook(file))
        {
            void Row(string name, int row, params XLCellValue[] values) { for (var i = 0; i < values.Length; i++) b.Worksheet(name).Cell(row, i + 2).Value = values[i]; }
            Row("Members", 8, "0012", "Meera Shah", "2024-01-01");
            Row("Loans", 8, "LN-001", "0012", "2026-01-01", 100000, 12, 5000, "2026-02-01");
            Row("Loan payments", 8, "LN-001", "2026-03-01", 500, "R-1050");
            Row("Loan payments", 9, "LN-001", "2026-02-10", 5000, "R-1048");
            Row("Savings deposits", 8, "0012", "2026-02-10", 500, "S-002");
            Row("Savings deposits", 9, "0012", "2026-01-10", 100, "S-001");
            Row("Savings withdrawals", 8, "0012", "2026-02-11", 150, "W-001"); b.Save();
        }
        Launch(); SignIn("admin", AdminPassword); Tab("Backup and export");
        Check(Named(Window(), "Import using export template", ControlType.Button).Current.IsEnabled && Named(Window(), "Import using simplified template", ControlType.Button).Current.IsEnabled, "Both Excel import formats are available");
        Click("Save simplified template"); ExcelFileDialog("Save simplified Excel template", "blank-simple.xlsx", "Save"); Status("Simplified Excel template saved");
        Check(File.Exists(Path.Combine(folder, "blank-simple.xlsx")), "Native save dialog creates simplified template");
        void Open()
        {
            Click("Import using simplified template"); ExcelFileDialog("Choose simplified Excel workbook", "simple.xlsx", "Open"); Window("Set up simplified import");
            ((ValuePattern)Find(Window("Set up simplified import"), new PropertyCondition(AutomationElement.AutomationIdProperty, "SimpleInterestThrough")).GetCurrentPattern(ValuePattern.Pattern)).SetValue("2026-02-28");
        }
        Open(); Click("Cancel", "Set up simplified import"); Check(Query("SELECT COUNT(*) FROM members") == "0", "Cancelling simplified setup changes no records");
        Open(); Click("Calculate and preview", "Set up simplified import"); Window("Review Excel import");
        Check(!Named(Window("Review Excel import"), "Import records", ControlType.Button).Current.IsEnabled, "Missing approval date prevents import");
        Click("Cancel", "Review Excel import");
        SimpleCell("Loanapprovaldates", 0, 1, "2026-01-01");
        SimpleTab("Savings setup"); SimpleCell("Savingssetup", 0, 1, "2026-01-01"); SimpleCell("Savingssetup", 0, 3, "2026-01-01");
        var grid = Find(Window("Set up simplified import"), new PropertyCondition(AutomationElement.AutomationIdProperty, "Savingssetup"));
        var cell = ((GridPattern)grid.GetCurrentPattern(GridPattern.Pattern)).GetItem(0, 2);
        ((InvokePattern)cell.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
        var combo = Find(grid, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ComboBox));
        ((ExpandCollapsePattern)combo.GetCurrentPattern(ExpandCollapsePattern.Pattern)).Expand();
        var choice = Find(combo, new AndCondition(new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem), new PropertyCondition(AutomationElement.NameProperty, "Monthly savings")));
        ((SelectionItemPattern)choice.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
        Capture("simple-import-setup"); Click("Calculate and preview", "Set up simplified import"); Window("Review Excel import");
        Check(Named(Window("Review Excel import"), "Import records", ControlType.Button).Current.IsEnabled, "Complete setup produces a calculated preview");
        ((SelectionItemPattern)Named(Window("Review Excel import"), "Balances after import", ControlType.TabItem).GetCurrentPattern(SelectionItemPattern.Pattern)).Select(); Capture("simple-import-calculated-balances");
        Check(Query("SELECT COUNT(*) FROM loans") == "0", "Calculation preview posts no loan or payment");
        Click("Cancel", "Review Excel import"); Window("Set up simplified import");
        Click("Calculate and preview", "Set up simplified import"); Click("Import records", "Review Excel import"); Status("Imported");
        var result = db.ReadExport(DateTimeOffset.UtcNow); var loan = result.Loans!.Single(); var balances = new MonthlyLoans(loan, result.LoanEntries!).Balances(new(2026, 3, 2));
        Check(balances.Principal == 96019.18m && balances.PostedInterest == 395.68m && balances.Overdue == 4500m, "Imported loan matches approved principal, interest and overdue figures");
        var savings = new SavingsBook(result.Savings); var account = savings.Accounts.Single();
        Check(savings.BalancePaise(account.Id, new(2026, 2, 11)) == 45000 && savings.Contributions(account.Id, new(2026, 2, 11)).All(c => c.Pending == 0), "Imported savings balance and contribution allocations reconcile");
        Check(Directory.GetFiles(Path.Combine(folder, "data", "BeforeImport")).Length == 1, "Calculated import creates one complete safety backup");
        Open(); Click("Calculate and preview", "Set up simplified import"); Window("Review Excel import");
        Check(!Named(Window("Review Excel import"), "Import records", ControlType.Button).Current.IsEnabled, "Repeating simplified import creates no duplicate records");
        Click("Cancel", "Review Excel import"); Click("Cancel", "Set up simplified import");
        Tab("Members"); SelectRow("MembersGrid", "0012"); Pass("Imported member appears after workspace refresh");
        CloseApp(); Console.WriteLine($"PASS: {passed} simplified Excel Windows UI checks.");
    }

    private static void SimpleTab(string name) => ((SelectionItemPattern)Named(Window("Set up simplified import"), name, ControlType.TabItem).GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
    private static void SimpleCell(string gridId, int row, int column, string value)
    {
        var grid = Find(Window("Set up simplified import"), new PropertyCondition(AutomationElement.AutomationIdProperty, gridId));
        var cell = ((GridPattern)grid.GetCurrentPattern(GridPattern.Pattern)).GetItem(row, column);
        ((ValuePattern)cell.GetCurrentPattern(ValuePattern.Pattern)).SetValue(value);
    }
}
