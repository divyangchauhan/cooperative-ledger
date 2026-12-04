using ClosedXML.Excel;
using CooperativeLedger.Application;
using CooperativeLedger.Domain;
using CooperativeLedger.Infrastructure;
using Microsoft.Data.Sqlite;

namespace CooperativeLedger.Tests;

public sealed class LoanPostingTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "LoanPostings", Guid.NewGuid().ToString("N"));
    private string Database => Path.Combine(folder, "ledger.sqlite");
    private readonly LedgerApplication app;
    private readonly Guid admin;
    private readonly LoanRecord loan;
    public LoanPostingTests()
    {
        app = Open(); app.Setup("Synthetic society", "admin", "synthetic-password"); admin = app.SignIn("admin", "synthetic-password");
        var member = app.SaveMember(admin, null, "0012", "Asha Shah", new(2020, 1, 1));
        loan = app.RecordLoan(admin, Guid.NewGuid(), member.Id, "00001", 100000, 12, new(2026, 1, 1), new(2026, 1, 1),
            LoanFrequency.Monthly, firstInstallmentOn: new(2026, 2, 1), agreedInstallment: 5000);
    }
    private LedgerApplication Open() => new(new SqliteLedgerStore(Database), new ExcelLedgerExporter());
    private void Example()
    {
        app.EnableMonthlyLoan(admin, loan.Id);
        app.RecordLoanPayment(admin, Guid.NewGuid(), loan.Id, new(2026, 2, 10), 5000, "late");
        app.RecordLoanPayment(admin, Guid.NewGuid(), loan.Id, new(2026, 3, 1), 500, "partial");
        app.RecordLoanPayment(admin, Guid.NewGuid(), loan.Id, new(2026, 3, 15), 14500, "extra");
        app.PostLoanInterest(admin, loan.Id, new(2026, 3, 31));
    }
    [Fact]
    public void Monthly_postings_and_allocations_survive_restart_backup_restore_and_excel()
    {
        Example(); var backup = Path.Combine(folder, "complete.sqlite"); app.Backup(admin, backup);
        app.RecordLoanPayment(admin, Guid.NewGuid(), loan.Id, new(2026, 4, 1), 5000, "later");
        app.Restore(admin, backup); var restarted = Open(); var token = restarted.SignIn("admin", "synthetic-password");
        var balance = restarted.GetLoanBalances(token, loan.Id, new(2026, 4, 2));
        Assert.Equal(81914.86m, balance.Principal); Assert.Equal(899.78m, balance.PostedInterest); Assert.Equal(5000, balance.Overdue);
        Assert.Equal(395.68m, restarted.GetLoanBalances(token, loan.Id, new(2026, 3, 2)).PostedInterest);
        var entries = restarted.GetLoanHistory(token, loan.Id); Assert.Equal(3, entries.Count(e => e.Kind == LoanEntryKind.Payment));
        Assert.Equal(10000, entries.Single(e => e.Reference == "extra").ExtraPrincipal);
        var export = Path.Combine(folder, "all.xlsx"); restarted.ExportExcel(token, export);
        using var workbook = new XLWorkbook(export);
        Assert.Equal(entries.Count + 1, workbook.Worksheet("Loan entries").RowsUsed().Count());
        Assert.Equal(4, workbook.Worksheet("Loan allocations").RowsUsed().Count());
        Assert.Equal(MonthlyLoans.Policy, workbook.Worksheet("Loans").Cell("N2").GetString());
        Assert.Contains(workbook.Worksheet("Loan entries").RowsUsed(), r => r.Cell(9).GetString() == "10000.00" && r.Cell(10).GetString() == "extra");
    }
    [Fact]
    public void Repeated_posting_and_payment_requests_preserve_records_and_audit()
    {
        app.EnableMonthlyLoan(admin, loan.Id); var request = Guid.NewGuid();
        var first = app.RecordLoanPayment(admin, request, loan.Id, new(2026, 2, 10), 5000, "late");
        var before = new SqliteLedgerStore(Database).ReadExport(DateTimeOffset.UtcNow);
        Assert.Equal(first.Id, app.RecordLoanPayment(admin, request, loan.Id, new(2026, 2, 10), 5000, "late").Id);
        app.PostLoanInterest(admin, loan.Id, new(2026, 1, 31)); app.EnableMonthlyLoan(admin, loan.Id);
        Assert.Throws<LedgerException>(() => app.RecordLoanPayment(admin, request, loan.Id, new(2026, 2, 10), 5001, "late"));
        var after = new SqliteLedgerStore(Database).ReadExport(DateTimeOffset.UtcNow);
        Assert.Equal(before.History.Count, after.History.Count); Assert.Equal(before.LoanEntries!.Count, after.LoanEntries!.Count);
    }
    [Fact]
    public void Failed_payment_does_not_leave_automatic_interest_or_installments_behind()
    {
        app.EnableMonthlyLoan(admin, loan.Id);
        Assert.Throws<LedgerException>(() => app.RecordLoanPayment(admin, Guid.NewGuid(), loan.Id, new(2026, 3, 1), 200000, "excess"));
        Assert.Empty(app.GetLoanHistory(admin, loan.Id));
        Assert.Throws<LedgerException>(() => app.RecordLoanPayment(admin, Guid.NewGuid(), loan.Id, DateOnly.FromDateTime(DateTime.Today).AddDays(1), 100, "future"));
        Assert.Throws<LedgerException>(() => app.PostLoanInterest(admin, loan.Id, new(2026, 1, 30)));
        app.PostLoanInterest(admin, loan.Id, new(2026, 1, 31));
        var before = app.GetLoanHistory(admin, loan.Id).Count;
        Assert.Throws<LedgerException>(() => app.RecordLoanPayment(admin, Guid.NewGuid(), loan.Id, new(2026, 1, 20), 100, "backdated"));
        Assert.Equal(before, app.GetLoanHistory(admin, loan.Id).Count);
    }
    [Fact]
    public void Only_administrator_can_enable_policy_and_staff_can_record_afterwards()
    {
        app.CreateStaff(admin, "operator", "synthetic-staff"); var staff = app.SignIn("operator", "synthetic-staff");
        Assert.Throws<LedgerException>(() => app.EnableMonthlyLoan(staff, loan.Id));
        Assert.Throws<LedgerException>(() => app.RecordLoanPayment(staff, Guid.NewGuid(), loan.Id, new(2026, 2, 1), 5000, "receipt"));
        app.EnableMonthlyLoan(admin, loan.Id);
        app.RecordLoanPayment(staff, Guid.NewGuid(), loan.Id, new(2026, 2, 1), 5000, "receipt");
        Assert.Single(app.GetLoanHistory(staff, loan.Id), e => e.Kind == LoanEntryKind.Payment);
    }
    [Theory]
    [InlineData("{\"garbage\":true}")]
    [InlineData("not JSON")]
    public void Corrupt_financial_history_cannot_replace_live_database(string payload)
    {
        Example(); var backup = Path.Combine(folder, "invalid.sqlite"); app.Backup(admin, backup);
        using (var db = new SqliteConnection($"Data Source={backup};Pooling=False"))
        {
            db.Open(); using var cmd = db.CreateCommand(); cmd.CommandText = "UPDATE loan_entries SET payload=$payload WHERE sequence=1";
            cmd.Parameters.AddWithValue("$payload", payload); cmd.ExecuteNonQuery();
        }
        Assert.Throws<LedgerException>(() => app.Restore(admin, backup));
        Assert.Equal(81914.86m, app.GetLoanBalances(admin, loan.Id, new(2026, 4, 1)).Principal);
    }
    [Fact]
    public void Register_only_schema_three_upgrades_and_preserves_loan_terms()
    {
        using (var db = new SqliteConnection($"Data Source={Database};Pooling=False"))
        {
            db.Open(); using var cmd = db.CreateCommand(); cmd.CommandText = "DROP TABLE loan_entries; PRAGMA user_version=3;"; cmd.ExecuteNonQuery();
        }
        var reopened = Open(); var token = reopened.SignIn("admin", "synthetic-password");
        Assert.Equal(loan, Assert.Single(reopened.SearchLoans(token)).Loan);
        Assert.Single(Directory.GetFiles(Path.Combine(folder, "BeforeUpgrade"), "schema-3-*.sqlite"));
        reopened.EnableMonthlyLoan(token, loan.Id);
        reopened.RecordLoanPayment(token, Guid.NewGuid(), loan.Id, new(2026, 2, 10), 5000, "late");
        Assert.Equal(96019.18m, reopened.GetLoanBalances(token, loan.Id, new(2026, 2, 10)).Principal);
    }
    [Fact]
    public void Tampered_interest_amount_is_rejected_even_with_valid_JSON()
    {
        Example(); var backup = Path.Combine(folder, "tampered.sqlite"); app.Backup(admin, backup);
        using (var db = new SqliteConnection($"Data Source={backup};Pooling=False"))
        {
            db.Open(); using var cmd = db.CreateCommand(); cmd.CommandText = "UPDATE loan_entries SET payload=json_set(payload,'$.AmountPaise',123) WHERE sequence=1"; cmd.ExecuteNonQuery();
        }
        Assert.Throws<LedgerException>(() => app.Restore(admin, backup));
    }
    public void Dispose() => Directory.Delete(folder, true);
}
