using ClosedXML.Excel;
using CooperativeLedger.Application;
using CooperativeLedger.Domain;
using CooperativeLedger.Infrastructure;
using Microsoft.Data.Sqlite;

namespace CooperativeLedger.Tests;

public sealed class MembershipPersistenceTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "LedgerDues", Guid.NewGuid().ToString("N"));
    private readonly LedgerApplication app;
    private readonly Guid admin;
    private string Database => Path.Combine(folder, "ledger.sqlite");
    public MembershipPersistenceTests()
    {
        app = Open(); app.Setup("Synthetic society", "admin", "synthetic-password"); admin = app.SignIn("admin", "synthetic-password");
    }
    private LedgerApplication Open() => new(new SqliteLedgerStore(Database), new ExcelLedgerExporter());
    private Member Member(BillingBasis basis = BillingBasis.Calendar, MembershipFrequency frequency = MembershipFrequency.Monthly)
        => app.SaveMember(admin, null, "0012", "Asha Shah", new(2024, 7, 16), membership: new(new(2024, 7, 16), null, frequency, basis));
    private void Fees() => app.AddFeePolicy(admin, new(2024, 1, 1), 310, 3660, 1, JoiningChargeMode.Prorated);

    [Fact]
    public void Duplicate_generation_preserves_original_charge_due_date_rules_and_audit()
    {
        var member = Member(); Fees();
        var first = app.GenerateDues(admin, member.Id, new(2024, 7, 20));
        app.AddFeePolicy(admin, new(2024, 7, 1), 620, 7320, 5, JoiningChargeMode.FullPeriod);
        var history = new SqliteLedgerStore(Database).ReadExport(DateTimeOffset.UtcNow).History.Count;
        Assert.Equal(first, app.GenerateDues(admin, member.Id, new(2024, 7, 30)));
        Assert.Equal(16000, first.AmountPaise); Assert.Equal(new DateOnly(2024, 7, 1), first.DueDate);
        Assert.Equal(history, new SqliteLedgerStore(Database).ReadExport(DateTimeOffset.UtcNow).History.Count);
        var next = app.GenerateDues(admin, member.Id, new(2024, 8, 1));
        Assert.Equal(62000, next.AmountPaise); Assert.Equal(new DateOnly(2024, 8, 5), next.DueDate);
    }

    [Fact]
    public void Partial_payments_remain_open_retries_are_safe_and_overpayment_is_rejected()
    {
        var member = Member(); Fees(); var charge = app.GenerateDues(admin, member.Id, new(2024, 7, 20));
        var request = Guid.NewGuid(); var payment = app.RecordDuesPayment(admin, request, charge.Id, new(2024, 7, 21), 60, "receipt-1");
        Assert.Equal(payment, app.RecordDuesPayment(admin, request, charge.Id, new(2024, 7, 21), 60, "receipt-1"));
        Assert.Throws<LedgerException>(() => app.RecordDuesPayment(admin, request, charge.Id, new(2024, 7, 21), 61, "receipt-1"));
        Assert.Throws<LedgerException>(() => app.RecordDuesPayment(admin, Guid.NewGuid(), charge.Id, new(2024, 7, 22), 100.01m, "too much"));
        var balance = Assert.Single(app.GetDues(admin, new(2024, 7, 22)));
        Assert.Equal(60, balance.Paid); Assert.Equal(100, balance.Outstanding); Assert.Equal(100, balance.Overdue);
        Assert.Equal(0, Assert.Single(app.GetDues(admin, new(2024, 7, 20))).Paid);
        app.RecordDuesPayment(admin, Guid.NewGuid(), charge.Id, new(2024, 7, 23), 100, "receipt-2");
        Assert.Equal(0, Assert.Single(app.GetDues(admin, new(2024, 7, 24))).Outstanding);
    }

    [Theory]
    [InlineData(MembershipFrequency.Monthly, 2024, 8, 15, 2024, 7, 16)]
    [InlineData(MembershipFrequency.Yearly, 2025, 7, 15, 2024, 7, 16)]
    public void Anniversary_due_date_is_period_start(MembershipFrequency frequency, int y, int m, int d, int dy, int dm, int dd)
    {
        var member = Member(BillingBasis.Anniversary, frequency); Fees();
        var charge = app.GenerateDues(admin, member.Id, new(y, m, d));
        Assert.Equal(new DateOnly(dy, dm, dd), charge.DueDate);
        Assert.Equal(charge.PeriodStart, charge.DueDate);
        Assert.Equal(0, Assert.Single(app.GetDues(admin, charge.DueDate)).Overdue);
    }

    [Fact]
    public void Date_changes_cannot_double_bill_overlapping_days_and_survive_restart()
    {
        var member = Member(); Fees(); app.GenerateDues(admin, member.Id, new(2024, 7, 20));
        var updated = app.SetMembership(admin, member.Id, new(new(2024, 7, 16), new(2025, 7, 15), MembershipFrequency.Yearly, BillingBasis.Anniversary), member.Revision);
        Assert.Throws<LedgerException>(() => app.GenerateDues(admin, member.Id, new(2024, 7, 20)));
        var restarted = Open(); var token = restarted.SignIn("admin", "synthetic-password");
        Assert.Equal(updated, Assert.Single(restarted.SearchMembers(token)));
    }

    [Fact]
    public void Backup_restore_and_excel_include_every_posted_financial_record()
    {
        var member = Member(); Fees(); var charge = app.GenerateDues(admin, member.Id, new(2024, 7, 20));
        var payment = app.RecordDuesPayment(admin, Guid.NewGuid(), charge.Id, new(2024, 7, 21), 60, "001");
        var backup = Path.Combine(folder, "backup.sqlite"); app.Backup(admin, backup);
        app.RecordDuesPayment(admin, Guid.NewGuid(), charge.Id, new(2024, 7, 22), 100, "002");
        app.Restore(admin, backup); var token = app.SignIn("admin", "synthetic-password");
        Assert.Equal(100, Assert.Single(app.GetDues(token, new(2024, 7, 22))).Outstanding);
        var snapshot = new SqliteLedgerStore(Database).ReadExport(DateTimeOffset.UtcNow);
        Assert.Equal(charge, Assert.Single(snapshot.Assessments!)); Assert.Equal(payment, Assert.Single(snapshot.Payments!));
        var export = Path.Combine(folder, "all.xlsx"); app.ExportExcel(token, export);
        using var workbook = new XLWorkbook(export);
        Assert.Equal("0012", workbook.Worksheet("Dues assessments").Cell("C2").GetString());
        Assert.Equal("160.00", workbook.Worksheet("Dues assessments").Cell("H2").GetString());
        Assert.Equal(charge.Id.ToString(), workbook.Worksheet("Dues payments").Cell("B2").GetString());
        Assert.Equal("60.00", workbook.Worksheet("Dues payments").Cell("D2").GetString());
        Assert.Equal("001", workbook.Worksheet("Dues payments").Cell("E2").GetString());
    }

    [Fact]
    public void Existing_schema_one_upgrades_with_safety_copy_and_old_backups_restore()
    {
        var member = Member();
        // Recreate the actual previous schema, without any dues tables or membership columns.
        using (var db = new SqliteConnection($"Data Source={Database};Pooling=False"))
        {
            db.Open(); using var cmd = db.CreateCommand(); cmd.CommandText = """
                DROP TABLE loan_entries; DROP TABLE loans; DROP TABLE dues_payments; DROP TABLE dues_assessments; DROP TABLE fee_policies;
                ALTER TABLE members DROP COLUMN membership_start; ALTER TABLE members DROP COLUMN membership_end;
                ALTER TABLE members DROP COLUMN frequency; ALTER TABLE members DROP COLUMN billing_basis;
                PRAGMA user_version=1;
                """; cmd.ExecuteNonQuery();
        }
        var legacy = Path.Combine(folder, "legacy.sqlite"); File.Copy(Database, legacy);
        var legacyBytes = File.ReadAllBytes(legacy); var upgraded = Open(); var token = upgraded.SignIn("admin", "synthetic-password");
        Assert.Equal(member.Terms, Assert.Single(upgraded.SearchMembers(token)).Terms);
        Assert.Single(Directory.GetFiles(Path.Combine(folder, "BeforeUpgrade"), "*.sqlite"));
        upgraded.Restore(token, legacy); token = upgraded.SignIn("admin", "synthetic-password");
        Assert.Single(upgraded.SearchMembers(token)); Assert.Equal(legacyBytes, File.ReadAllBytes(legacy));
        upgraded.AddFeePolicy(token, new(2024, 1, 1), 310, 3660, 1, JoiningChargeMode.FullPeriod);
        Assert.Equal(310, upgraded.GenerateDues(token, member.Id, new(2024, 7, 20)).Amount);
    }

    [Fact]
    public void Only_admin_can_add_fees_and_precision_is_validated()
    {
        app.CreateStaff(admin, "staff", "synthetic-staff"); var staff = app.SignIn("staff", "synthetic-staff");
        Assert.Throws<LedgerException>(() => app.AddFeePolicy(staff, new(2024, 1, 1), 100, 1000, 1, JoiningChargeMode.FullPeriod));
        Assert.Throws<LedgerException>(() => app.AddFeePolicy(admin, new(2024, 1, 1), 100.001m, 1000, 1, JoiningChargeMode.FullPeriod));
        Fees(); Assert.Throws<LedgerException>(Fees); var member = Member();
        Assert.Equal(160, app.GenerateDues(staff, member.Id, new(2024, 7, 20)).Amount);
    }
    public void Dispose() => Directory.Delete(folder, true);
}
