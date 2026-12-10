using ClosedXML.Excel;
using CooperativeLedger.Application;
using CooperativeLedger.Domain;
using CooperativeLedger.Infrastructure;
using Microsoft.Data.Sqlite;

namespace CooperativeLedger.Tests;

public sealed class SimpleExcelImportTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "CooperativeLedger.SimpleExcelTests", Guid.NewGuid().ToString("N"));
    private readonly SqliteLedgerStore store;
    private readonly LedgerApplication app;
    private readonly Guid session;
    private readonly string file;
    private readonly Clock clock = new();
    private const string Password = "synthetic-password";
    public SimpleExcelImportTests()
    {
        Directory.CreateDirectory(folder); store = new(Path.Combine(folder, "ledger.sqlite"));
        app = new(store, new ExcelLedgerExporter(), clock); app.Setup("Target", "admin", Password); session = app.SignIn("admin", Password);
        file = Path.Combine(folder, "simple.xlsx"); app.SaveSimpleExcelTemplate(session, file);
    }
    private void Edit(Action<XLWorkbook> edit) { using var workbook = new XLWorkbook(file); edit(workbook); workbook.Save(); }
    private static void Row(XLWorkbook b, string sheet, int row, params XLCellValue[] values)
    { for (var i = 0; i < values.Length; i++) b.Worksheet(sheet).Cell(row, i + 2).Value = values[i]; }
    private void Seed(bool extra = false)
    {
        Edit(b =>
        {
            Row(b, "Members", 8, "0012", "Meera Shah", new DateTime(2024, 1, 1));
            Row(b, "Loans", 8, "LN-001", "0012", new DateTime(2026, 1, 1), 100000, 12, 5000, new DateTime(2026, 2, 1), new DateTime(2026, 1, 1));
            // Deliberately unsorted dates. Interest must follow dated cash flows.
            Row(b, "Loan payments", 8, "LN-001", new DateTime(2026, 3, 1), 500, "R-1050");
            Row(b, "Loan payments", 9, "LN-001", new DateTime(2026, 2, 10), 5000, "R-1048");
            if (extra) Row(b, "Loan payments", 10, "LN-001", new DateTime(2026, 3, 15), 14500, "R-1051");
            Row(b, "Savings deposits", 8, "0012", new DateTime(2026, 2, 10), 500, "S-002");
            Row(b, "Savings deposits", 9, "0012", new DateTime(2026, 1, 10), 100, "S-001");
            Row(b, "Savings withdrawals", 8, "0012", new DateTime(2026, 2, 11), 150, "W-001");
        });
    }
    private SimpleImportOptions Options(SimpleImportSetup setup, Guid? scheme = null, bool march = false) => new(
        march ? new(2026, 3, 31) : new(2026, 2, 28), setup.Approvals.Select(a => a with { ApprovedOn = new(2026, 1, 1) }).ToArray(),
        setup.Accounts.Select(a => a with { OpenedOn = a.OpenedOn ?? new(2026, 1, 1), SchemeId = scheme ?? Guid.Empty, FirstMonth = scheme is null ? null : new(2026, 1, 1) }).ToArray(),
        setup.SameDayOrders.Select(o => o with { DepositsFirst = true }).ToArray());
    private ExcelImportPreview Preview(SimpleImportSetup setup, SimpleImportOptions options)
    { var result = app.PreviewSimpleExcelImport(session, setup.Id, options); Assert.Empty(result.Issues); return result; }

    [Theory]
    [InlineData(false, 96019.18, 395.68)]
    [InlineData(true, 81914.86, 899.78)]
    public void Raw_transactions_calculate_approved_loan_and_savings_examples(bool extra, decimal principal, decimal interest)
    {
        Seed(extra); var policy = app.SaveSavingsPolicy(session, null, "Monthly savings", new(2026, 1, 1), 200, 10, 4);
        var setup = app.PrepareSimpleExcelImport(session, file); Assert.Empty(setup.Issues);
        var options = Options(setup, policy.SchemeId, extra); var preview = Preview(setup, options);
        var balance = Assert.Single(preview.Balances);
        Assert.Equal(principal, balance.CalculatedLoanPrincipal); Assert.Equal(interest, balance.PostedLoanInterest); Assert.Equal(450, balance.Savings); Assert.Equal(0, balance.DuesUnpaid);
        Assert.Empty(store.GetMembers()); Assert.Empty(store.GetLoans());
        var receipt = app.ImportExcel(session, preview.Id); Assert.True(File.Exists(receipt.SafetyBackupPath));
        var loan = Assert.Single(store.GetLoans()); Assert.Equal(MonthlyLoans.Policy, loan.CalculationRulesVersion);
        var history = store.ReadExport(clock.GetUtcNow()).LoanEntries!;
        Assert.Equal(1019.18m, history.Single(e => e.Kind == LoanEntryKind.Interest && e.Date == new DateOnly(2026, 1, 31)).Amount);
        Assert.Equal(895.68m, history.Single(e => e.Kind == LoanEntryKind.Interest && e.Date == new DateOnly(2026, 2, 28)).Amount);
        Assert.Equal(3980.82m, history.Single(e => e.Reference == "R-1048").Principal);
        Assert.Equal(0m, history.Single(e => e.Reference == "R-1050").Principal);
        if (extra) Assert.Equal(10000m, history.Single(e => e.Reference == "R-1051").ExtraPrincipal);
        else Assert.Equal(4500m, app.GetLoanBalances(session, loan.Id, new(2026, 3, 2)).Overdue);
        var member = Assert.Single(store.GetMembers()); var savings = app.GetMemberSavings(session, member.Id, new(2026, 2, 11));
        Assert.Equal(450m, savings.Balance); Assert.Equal(0m, savings.Pending); Assert.Equal(200m, savings.Prepaid);
        Assert.Equal(new long[] { 10000, 20000, 20000 }, savings.Transactions.Single(t => t.Reference == "S-002").Allocations.Select(a => a.AmountPaise));
        Assert.Equal(3, savings.Transactions.Count); // No fabricated interest-credit transaction.
        var before = ExcelImportRules.Fingerprint(store.ReadExport(clock.GetUtcNow()));
        var repeatSetup = app.PrepareSimpleExcelImport(session, file); var repeat = Preview(repeatSetup, Options(repeatSetup, policy.SchemeId, extra));
        Assert.Equal(0, repeat.Added); Assert.False(repeat.CanImport); Assert.Equal(0, app.ImportExcel(session, repeat.Id).Added);
        Assert.Equal(before, ExcelImportRules.Fingerprint(store.ReadExport(clock.GetUtcNow())));
        var exported = Path.Combine(folder, "export.xlsx"); app.ExportExcel(session, exported);
        var target = new LedgerApplication(new SqliteLedgerStore(Path.Combine(folder, "copy.sqlite")), new ExcelLedgerExporter(), clock);
        target.Setup("Copy", "admin", Password); var other = target.SignIn("admin", Password); var roundtrip = target.PreviewExcelImport(other, exported);
        Assert.Empty(roundtrip.Issues); target.ImportExcel(other, roundtrip.Id); Assert.Equal(balance.CalculatedLoanPrincipal, roundtrip.Balances.Single().CalculatedLoanPrincipal);
    }

    [Fact]
    public void No_payment_loan_still_gets_interest_and_installments_through_cutoff()
    {
        Seed(); Edit(b => b.Worksheet("Loan payments").Rows(8, 9).Clear(XLClearOptions.Contents));
        var setup = app.PrepareSimpleExcelImport(session, file); var preview = Preview(setup, Options(setup)); app.ImportExcel(session, preview.Id);
        var loan = Assert.Single(store.GetLoans()); var balances = app.GetLoanBalances(session, loan.Id, new(2026, 3, 2));
        Assert.Equal(100000m, balances.Principal); Assert.Equal(1939.73m, balances.PostedInterest); Assert.Equal(10000m, balances.Overdue);
    }

    [Theory]
    [InlineData("formula")]
    [InlineData("numeric-member")]
    [InlineData("fractional-paisa")]
    [InlineData("bad-header")]
    [InlineData("unknown-sheet")]
    [InlineData("bad-date")]
    public void Malformed_templates_are_rejected_before_setup(string problem)
    {
        Seed(); Edit(b =>
        {
            switch (problem)
            {
                case "formula": b.Worksheet("Loan payments").Cell("D8").FormulaA1 = "500+1"; break;
                case "numeric-member": b.Worksheet("Members").Cell("B8").Value = 12; break;
                case "fractional-paisa": b.Worksheet("Loan payments").Cell("D8").Value = 0.001; break;
                case "bad-header": b.Worksheet("Loans").Cell("E7").Value = "Outstanding balance"; break;
                case "unknown-sheet": b.AddWorksheet("Interest").Cell("A1").Value = 100; break;
                case "bad-date": b.Worksheet("Loan payments").Cell("C8").Value = "2026-02-31"; break;
            }
        });
        var setup = app.PrepareSimpleExcelImport(session, file); Assert.NotEmpty(setup.Issues); Assert.Equal(Guid.Empty, setup.Id); Assert.Empty(store.GetMembers());
    }

    [Theory]
    [InlineData("missing-member")]
    [InlineData("missing-loan")]
    [InlineData("duplicate-member")]
    [InlineData("duplicate-receipt")]
    [InlineData("overpayment")]
    [InlineData("overdraft")]
    [InlineData("future-date")]
    [InlineData("unsupported-due-date")]
    public void Inconsistent_records_cannot_commit_any_part_of_the_workbook(string problem)
    {
        Seed(); Edit(b =>
        {
            switch (problem)
            {
                case "missing-member": b.Worksheet("Loans").Cell("C8").Value = "0099"; break;
                case "missing-loan": b.Worksheet("Loan payments").Cell("B8").Value = "unknown"; break;
                case "duplicate-member": b.Worksheet("Members").Row(8).CopyTo(b.Worksheet("Members").Row(9)); break;
                case "duplicate-receipt": b.Worksheet("Loan payments").Row(8).CopyTo(b.Worksheet("Loan payments").Row(10)); break;
                case "overpayment": b.Worksheet("Loan payments").Cell("D8").Value = 200000; break;
                case "overdraft": b.Worksheet("Savings withdrawals").Cell("D8").Value = 601; break;
                case "future-date": b.Worksheet("Savings deposits").Cell("C8").Value = "2099-01-01"; break;
                case "unsupported-due-date": b.Worksheet("Loans").Cell("H8").Value = "2026-02-02"; break;
            }
        });
        var setup = app.PrepareSimpleExcelImport(session, file); Assert.Empty(setup.Issues);
        var preview = app.PreviewSimpleExcelImport(session, setup.Id, Options(setup)); Assert.NotEmpty(preview.Issues); Assert.False(preview.CanImport);
        Assert.Throws<LedgerException>(() => app.ImportExcel(session, preview.Id)); Assert.Empty(store.GetMembers()); Assert.Empty(store.GetLoans());
    }

    [Fact]
    public void Missing_dates_policy_and_same_day_order_need_explicit_choices()
    {
        Seed(); Edit(b => { b.Worksheet("Loans").Cell("I8").Clear(XLClearOptions.Contents); b.Worksheet("Savings withdrawals").Cell("C8").Value = "2026-01-10"; });
        var setup = app.PrepareSimpleExcelImport(session, file);
        Assert.Single(setup.Approvals); Assert.Single(setup.Accounts); Assert.Single(setup.SameDayOrders);
        var incomplete = new SimpleImportOptions(new(2026, 2, 28), setup.Approvals, setup.Accounts, setup.SameDayOrders);
        Assert.Contains(app.PreviewSimpleExcelImport(session, setup.Id, incomplete).Issues, i => i.Message.Contains("approval"));
        incomplete = incomplete with { Approvals = Options(setup).Approvals };
        Assert.Contains(app.PreviewSimpleExcelImport(session, setup.Id, incomplete).Issues, i => i.Message.Contains("opening"));
        incomplete = incomplete with { Accounts = [new("0012", new(2026, 1, 1), null, null)] };
        Assert.Contains(app.PreviewSimpleExcelImport(session, setup.Id, incomplete).Issues, i => i.Message.Contains("policy"));
        incomplete = incomplete with { Accounts = Options(setup).Accounts };
        Assert.Contains(app.PreviewSimpleExcelImport(session, setup.Id, incomplete).Issues, i => i.Message.Contains("order"));
        // The first deposit is only 100. A 150 withdrawal must fail even when deposits go first.
        Assert.Contains(app.PreviewSimpleExcelImport(session, setup.Id, Options(setup)).Issues, i => i.Message.Contains("available savings"));
        Edit(b => b.Worksheet("Savings withdrawals").Cell("D8").Value = 50);
        setup = app.PrepareSimpleExcelImport(session, file);
        var withdrawalsFirst = Options(setup) with { SameDayOrders = [new("0012", new(2026, 1, 10), false)] };
        Assert.NotEmpty(app.PreviewSimpleExcelImport(session, setup.Id, withdrawalsFirst).Issues);
        Assert.Equal(550m, Preview(setup, Options(setup)).Balances.Single().Savings);
    }

    [Fact]
    public void Preview_is_frozen_session_bound_and_invalidated_by_ledger_changes()
    {
        Seed(); var setup = app.PrepareSimpleExcelImport(session, file);
        var other = app.SignIn("admin", Password);
        Assert.Throws<LedgerException>(() => app.PreviewSimpleExcelImport(other, setup.Id, Options(setup)));
        Edit(b => b.Worksheet("Members").Cell("C8").Value = "Changed after setup");
        var preview = Preview(setup, Options(setup)); app.ImportExcel(session, preview.Id);
        Assert.Equal("Meera Shah", store.GetMembers().Single().FullName);
        setup = app.PrepareSimpleExcelImport(session, file);
        app.SaveMember(session, null, "0099", "Local change", new(2024, 1, 1));
        Assert.Throws<LedgerException>(() => app.PreviewSimpleExcelImport(session, setup.Id, Options(setup)));
        setup = app.PrepareSimpleExcelImport(session, file); app.CancelSimpleExcelImport(session, setup.Id);
        Assert.Throws<LedgerException>(() => app.PreviewSimpleExcelImport(session, setup.Id, Options(setup)));
        setup = app.PrepareSimpleExcelImport(session, file); clock.Now += TimeSpan.FromMinutes(31);
        Assert.Throws<LedgerException>(() => app.PreviewSimpleExcelImport(session, setup.Id, Options(setup)));
        app.CreateStaff(session, "staff", Password); var staff = app.SignIn("staff", Password);
        Assert.Throws<LedgerException>(() => app.PrepareSimpleExcelImport(staff, file));
        Assert.Throws<LedgerException>(() => app.SaveSimpleExcelTemplate(staff, Path.Combine(folder, "staff.xlsx")));
        Assert.Throws<LedgerException>(() => app.PreviewSimpleExcelImport(staff, setup.Id, Options(setup)));
    }

    [Fact]
    public void Existing_manual_member_matches_by_identifier_and_conflicting_receipts_block()
    {
        var existing = app.SaveMember(session, null, "0012", "Meera Shah", new(2024, 1, 1)); Seed();
        var setup = app.PrepareSimpleExcelImport(session, file); app.ImportExcel(session, Preview(setup, Options(setup)).Id);
        Assert.Equal(existing.Id, store.GetMembers().Single().Id);
        Edit(b => b.Worksheet("Loan payments").Cell("D8").Value = 501);
        setup = app.PrepareSimpleExcelImport(session, file);
        Assert.Contains(app.PreviewSimpleExcelImport(session, setup.Id, Options(setup)).Issues, i => i.Message.Contains("different details"));
        Assert.Equal(96019.18m, app.GetLoanBalances(session, store.GetLoans().Single().Id, new(2026, 3, 2)).Principal);
    }

    [Fact]
    public void Template_formats_and_100_members_work_without_financial_rows()
    {
        Edit(b => { for (var i = 1; i <= 100; i++) Row(b, "Members", i + 7, i.ToString("0000"), "Synthetic member " + i, "2024-01-01"); });
        var setup = app.PrepareSimpleExcelImport(session, file); var preview = Preview(setup, Options(setup));
        Assert.Equal(100, preview.Added); app.ImportExcel(session, preview.Id); Assert.Equal(100, store.GetMembers().Count);
        Assert.Empty(store.GetLoans()); Assert.Empty(store.GetSavings().Transactions);
        Assert.Throws<IOException>(() => app.SaveSimpleExcelTemplate(session, file));
        Assert.NotEmpty(app.PreviewExcelImport(session, file).Issues);
        var exported = Path.Combine(folder, "full.xlsx"); app.ExportExcel(session, exported);
        Assert.NotEmpty(app.PrepareSimpleExcelImport(session, exported).Issues);
    }

    private sealed class Clock : TimeProvider
    { public DateTimeOffset Now = new(2026, 4, 2, 12, 0, 0, TimeSpan.Zero); public override DateTimeOffset GetUtcNow() => Now; }
    public void Dispose() { SqliteConnection.ClearAllPools(); Directory.Delete(folder, true); }
}
