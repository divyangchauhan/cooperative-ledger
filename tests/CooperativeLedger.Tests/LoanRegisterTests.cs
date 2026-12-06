using ClosedXML.Excel;
using CooperativeLedger.Application;
using CooperativeLedger.Domain;
using CooperativeLedger.Infrastructure;
using Microsoft.Data.Sqlite;

namespace CooperativeLedger.Tests;

public sealed class LoanRegisterTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "LedgerLoans", Guid.NewGuid().ToString("N"));
    private readonly LedgerApplication app;
    private readonly Guid admin;
    private readonly Member member;
    private string Database => Path.Combine(folder, "ledger.sqlite");
    public LoanRegisterTests()
    {
        app = Open(); app.Setup("Synthetic society", "admin", "synthetic-password"); admin = app.SignIn("admin", "synthetic-password");
        member = app.SaveMember(admin, null, "0012", "Asha Shah", new(2020, 1, 1));
    }
    private LedgerApplication Open() => new(new SqliteLedgerStore(Database), new ExcelLedgerExporter());
    private LoanRecord Record(Guid? request = null, string reference = "00001", decimal principal = 100000, decimal rate = 12.3456m,
        LoanFrequency repayment = LoanFrequency.Yearly, Guid? token = null)
        => app.RecordLoan(token ?? admin, request ?? Guid.NewGuid(), member.Id, reference, principal, rate, new(2024, 1, 1), new(2024, 1, 10),
            repayment, LoanFrequency.Monthly, new(2025, 1, 10), 20000, "=synthetic terms");

    [Fact]
    public void Approved_terms_survive_restart_and_member_edits_without_inventing_balances()
    {
        var loan = Record(); var edited = app.SaveMember(admin, member.Id, "00012", "Asha S Shah", member.JoiningDate, member.Revision);
        var reopened = Open(); var token = reopened.SignIn("admin", "synthetic-password");
        var found = Assert.Single(reopened.SearchLoans(token, "00001")); Assert.Equal(loan, found.Loan);
        Assert.Equal("00012", found.MemberId); Assert.Equal(edited.FullName, found.FullName);
        Assert.Single(reopened.SearchLoans(token, "SHAH")); Assert.Single(reopened.SearchLoans(token, "00012"));
        Assert.Empty(reopened.SearchLoans(token, "absent"));
        Assert.Equal(100000m, found.OriginalPrincipal); Assert.Equal(12.3456m, found.AnnualRatePercent);
        Assert.Equal(LoanFrequency.Monthly, loan.InterestPostingFrequency); Assert.Equal(LoanFrequency.Yearly, loan.RepaymentFrequency);
        Assert.Null(loan.CalculationRulesVersion);
    }

    [Fact]
    public void Retry_does_not_duplicate_loan_or_audit_and_conflicting_references_are_rejected()
    {
        var id = Guid.NewGuid(); var loan = Record(id, "Ab-0001");
        var before = new SqliteLedgerStore(Database).ReadExport(DateTimeOffset.UtcNow).History.Count;
        Assert.Equal(loan, Record(id, "Ab-0001"));
        Assert.Throws<LedgerException>(() => Record(id, "Ab-0001", principal: 90000));
        Assert.Throws<LedgerException>(() => Record(reference: " ab-0001 "));
        var snapshot = new SqliteLedgerStore(Database).ReadExport(DateTimeOffset.UtcNow);
        Assert.Single(snapshot.Loans!); Assert.Equal(before, snapshot.History.Count);
        Assert.Contains(snapshot.History, h => h.Action == "Disbursed loan recorded" && h.Actor == "admin");
    }

    [Theory]
    [InlineData("0", "12")]
    [InlineData("-1", "12")]
    [InlineData("100.001", "12")]
    [InlineData("1000000000.01", "12")]
    [InlineData("100", "-1")]
    [InlineData("100", "12.12345")]
    public void Invalid_money_or_rate_cannot_create_a_record(string principal, string rate)
    {
        Assert.Throws<LedgerException>(() => Record(principal: decimal.Parse(principal, System.Globalization.CultureInfo.InvariantCulture),
            rate: decimal.Parse(rate, System.Globalization.CultureInfo.InvariantCulture)));
        Assert.Empty(app.SearchLoans(admin));
    }

    [Fact]
    public void Invalid_dates_optional_terms_members_and_frequencies_are_rejected()
    {
        LoanRecord Save(DateOnly approved, DateOnly disbursed, DateOnly? first = null, decimal? amount = null, Guid? memberId = null)
            => app.RecordLoan(admin, Guid.NewGuid(), memberId ?? member.Id, "1", 100000, 12, approved, disbursed, LoanFrequency.Monthly,
                firstInstallmentOn: first, agreedInstallment: amount);
        Assert.Throws<LedgerException>(() => Save(new(2024, 1, 11), new(2024, 1, 10)));
        Assert.Throws<LedgerException>(() => Save(new(2024, 1, 1), DateOnly.FromDateTime(DateTime.Today).AddDays(1)));
        Assert.Throws<LedgerException>(() => Save(new(2024, 1, 1), new(2024, 1, 10), new(2024, 1, 9), 100));
        Assert.Throws<LedgerException>(() => Save(new(2024, 1, 1), new(2024, 1, 10), amount: 100));
        Assert.Throws<LedgerException>(() => Save(new(2024, 1, 1), new(2024, 1, 10), first: new(2024, 2, 1)));
        Assert.Throws<LedgerException>(() => Save(new(2024, 1, 1), new(2024, 1, 10), memberId: Guid.NewGuid()));
        Assert.Throws<LedgerException>(() => Record(repayment: (LoanFrequency)2));
        Assert.Throws<LedgerException>(() => Record(reference: "\t"));
        Assert.Throws<LedgerException>(() => Record(request: Guid.Empty));
        Assert.Null(Save(new(2024, 1, 1), new(2024, 1, 10)).AgreedInstallment);
    }

    [Fact]
    public void Staff_can_record_disbursements_but_signed_out_sessions_cannot()
    {
        app.CreateStaff(admin, "operator", "synthetic-staff"); var staff = app.SignIn("operator", "synthetic-staff");
        Record(token: staff); Assert.Single(app.SearchLoans(staff)); app.SignOut(staff);
        Assert.Throws<LedgerException>(() => Record(reference: "2", token: staff));
        Assert.Throws<LedgerException>(() => app.SearchLoans(staff));
    }

    [Fact]
    public void Backup_restore_and_excel_preserve_terms_text_references_and_audit()
    {
        var loan = Record(); var backup = Path.Combine(folder, "backup.sqlite"); app.Backup(admin, backup);
        Record(reference: "later"); app.Restore(admin, backup); var token = app.SignIn("admin", "synthetic-password");
        Assert.Equal(loan, Assert.Single(app.SearchLoans(token)).Loan);
        var export = Path.Combine(folder, "all.xlsx"); app.ExportExcel(token, export);
        using var workbook = new XLWorkbook(export); var sheet = workbook.Worksheet("Loans");
        Assert.Equal("0012", sheet.Cell("C2").GetString()); Assert.Equal("00001", sheet.Cell("D2").GetString());
        Assert.Equal("100000.00", sheet.Cell("E2").GetString()); Assert.Equal("12.3456", sheet.Cell("F2").GetString());
        Assert.Equal("Yearly", sheet.Cell("I2").GetString()); Assert.Equal("Monthly", sheet.Cell("J2").GetString());
        Assert.Equal("2025-01-10", sheet.Cell("K2").GetString()); Assert.Equal("20000.00", sheet.Cell("L2").GetString());
        Assert.Equal("=synthetic terms", sheet.Cell("M2").GetString()); Assert.False(sheet.Cell("M2").HasFormula);
        Assert.Equal("Rules not configured", sheet.Cell("N2").GetString());
    }

    [Fact]
    public void Schema_two_upgrade_and_restore_keep_members_dues_and_original_backup()
    {
        app.SetMembership(admin, member.Id, new(member.JoiningDate, null, MembershipFrequency.Monthly, BillingBasis.Calendar), member.Revision);
        app.AddFeePolicy(admin, new(2024, 1, 1), 100, 1200, 1, JoiningChargeMode.FullPeriod);
        var charge = app.GenerateDues(admin, member.Id, new(2024, 2, 1));
        Sql("DROP TABLE loan_entries; DROP TABLE loans; PRAGMA user_version=2;");
        var backup = Path.Combine(folder, "schema2.sqlite"); File.Copy(Database, backup); var bytes = File.ReadAllBytes(backup);
        var upgraded = Open(); var token = upgraded.SignIn("admin", "synthetic-password");
        Assert.Equal(100, Assert.Single(upgraded.GetDues(token, new(2024, 3, 1))).Outstanding);
        Assert.Empty(upgraded.SearchLoans(token));
        Assert.Single(Directory.GetFiles(Path.Combine(folder, "BeforeUpgrade"), "schema-2-*.sqlite"));
        Record(); upgraded.Restore(token, backup); token = upgraded.SignIn("admin", "synthetic-password");
        Assert.Empty(upgraded.SearchLoans(token)); Assert.Equal(bytes, File.ReadAllBytes(backup));
        Assert.Equal(charge, Assert.Single(new SqliteLedgerStore(Database).GetAssessments()));
        upgraded.RecordLoan(token, Guid.NewGuid(), member.Id, "restored", 100000, 12, new(2024, 1, 1), new(2024, 1, 10), LoanFrequency.Monthly);
        Assert.Single(upgraded.SearchLoans(token));
    }

    [Fact]
    public void Invalid_loan_in_backup_is_rejected_before_replacing_live_records()
    {
        Record(); var backup = Path.Combine(folder, "invalid.sqlite"); app.Backup(admin, backup);
        using (var db = new SqliteConnection($"Data Source={backup};Pooling=False"))
        { db.Open(); using var cmd = db.CreateCommand(); cmd.CommandText = "UPDATE loans SET annual_rate='-1'"; cmd.ExecuteNonQuery(); }
        Assert.Throws<LedgerException>(() => app.Restore(admin, backup)); Assert.Single(app.SearchLoans(admin));
    }
    private void Sql(string sql)
    {
        using var db = new SqliteConnection($"Data Source={Database};Pooling=False"); db.Open();
        using var command = db.CreateCommand(); command.CommandText = sql; command.ExecuteNonQuery();
    }
    public void Dispose() => Directory.Delete(folder, true);
}
