using ClosedXML.Excel;
using CooperativeLedger.Application;
using CooperativeLedger.Domain;
using CooperativeLedger.Infrastructure;
using Microsoft.Data.Sqlite;

namespace CooperativeLedger.Tests;

public sealed class ExcelImportTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "CooperativeLedger.ExcelTests", Guid.NewGuid().ToString("N"));
    private const string Password = "synthetic-password";
    public ExcelImportTests() => Directory.CreateDirectory(folder);
    private (LedgerApplication App, SqliteLedgerStore Store, Guid Session, string Path) Ledger(string name)
    {
        var path = Path.Combine(folder, name, "ledger.sqlite");
        var store = new SqliteLedgerStore(path); var app = new LedgerApplication(store, new ExcelLedgerExporter());
        app.Setup(name, "admin", Password);
        return (app, store, app.SignIn("admin", Password), path);
    }
    private static void Seed(LedgerApplication app, Guid session)
    {
        var member = app.SaveMember(session, null, "0012", "Meera Shah", new(2024, 1, 1));
        app.AddFeePolicy(session, new(2024, 1, 1), 100, 1200, 1, JoiningChargeMode.FullPeriod);
        var assessment = app.GenerateDues(session, member.Id, new(2026, 1, 1));
        app.RecordDuesPayment(session, Guid.NewGuid(), assessment.Id, new(2026, 1, 10), 600, "D-001");
        var loan = app.RecordLoan(session, Guid.NewGuid(), member.Id, "LN-0001", 100000, 12, new(2026, 1, 1), new(2026, 1, 1),
            LoanFrequency.Monthly, firstInstallmentOn: new(2026, 2, 1), agreedInstallment: 5000);
        app.EnableMonthlyLoan(session, loan.Id);
        app.RecordLoanPayment(session, Guid.NewGuid(), loan.Id, new(2026, 2, 10), 5000, "R-1048");
        app.RecordLoanPayment(session, Guid.NewGuid(), loan.Id, new(2026, 3, 1), 500, "R-1050");
        var account = app.OpenSavingsAccount(session, member.Id, new(2026, 1, 1));
        var policy = app.SaveSavingsPolicy(session, null, "Monthly savings", new(2026, 1, 1), 200, 10, 0);
        app.EnrollSavings(session, account.Id, policy.SchemeId, new(2026, 1, 1));
        app.RecordSavingsTransaction(session, Guid.NewGuid(), account.Id, new(2026, 1, 10), SavingsTransactionKind.Deposit, 100, "S-001");
        app.RecordSavingsTransaction(session, Guid.NewGuid(), account.Id, new(2026, 2, 10), SavingsTransactionKind.Deposit, 500, "S-002");
        app.RecordSavingsTransaction(session, Guid.NewGuid(), account.Id, new(2026, 2, 11), SavingsTransactionKind.Withdrawal, 150, "W-001");
    }
    private string Export(LedgerApplication app, Guid session, string name = "export.xlsx")
    { var path = Path.Combine(folder, name); app.ExportExcel(session, path); return path; }
    private static void Edit(string path, Action<XLWorkbook> edit)
    { using var book = new XLWorkbook(path); edit(book); book.Save(); }
    private static IXLCell Cell(XLWorkbook book, string sheet, string header, int row = 2)
    {
        var ws = book.Worksheet(sheet);
        return ws.Cell(row, ws.Row(1).CellsUsed().Single(c => c.GetString() == header).Address.ColumnNumber);
    }
    private static string Hash(SqliteLedgerStore store) => ExcelImportRules.Fingerprint(store.ReadExport(DateTimeOffset.UtcNow));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Full_export_round_trip_reconciles_approved_examples_and_preserves_target_accounts(bool split)
    {
        var source = Ledger("source"); Seed(source.App, source.Session);
        source.App.CreateStaff(source.Session, "source-only", Password);
        var file = Path.Combine(folder, "source.xlsx");
        new ExcelLedgerExporter(split ? 2 : 1_048_575).Export(source.Store.ReadExport(DateTimeOffset.UtcNow), file);
        var originalFile = File.ReadAllBytes(file);
        var target = Ledger("target"); target.App.CreateStaff(target.Session, "target-only", Password);
        var historyBefore = target.Store.ReadExport(DateTimeOffset.UtcNow).History.Count;
        var preview = target.App.PreviewExcelImport(target.Session, file);
        Assert.Empty(preview.Issues); Assert.True(preview.CanImport);
        Assert.Empty(target.App.SearchMembers(target.Session));
        Assert.False(Directory.Exists(Path.Combine(Path.GetDirectoryName(target.Path)!, "BeforeImport")));
        var row = Assert.Single(preview.Balances);
        Assert.Equal("0012", row.MemberId); Assert.Equal(600m, row.DuesUnpaid); Assert.Equal(450m, row.Savings);
        Assert.Equal(96019.18m, row.CalculatedLoanPrincipal); Assert.Equal(395.68m, row.PostedLoanInterest);
        var receipt = target.App.ImportExcel(target.Session, preview.Id);
        Assert.True(File.Exists(receipt.SafetyBackupPath));
        Assert.Empty(SqliteLedgerStore.OpenExisting(receipt.SafetyBackupPath!).GetMembers());
        Assert.Equal(Hash(source.Store), Hash(target.Store));
        Assert.Equal("target", target.App.SocietyName);
        Assert.Equal(2, target.App.GetStaff(target.Session).Count);
        Assert.NotEqual(Guid.Empty, target.App.SignIn("target-only", Password));
        Assert.Throws<LedgerException>(() => target.App.SignIn("source-only", Password));
        Assert.Equal(historyBefore + 1, target.Store.ReadExport(DateTimeOffset.UtcNow).History.Count);
        Assert.Equal(originalFile, File.ReadAllBytes(file));
        var second = target.App.PreviewExcelImport(target.Session, file);
        Assert.Empty(second.Issues); Assert.Equal(0, second.Added); Assert.False(second.CanImport);
        Assert.Equal(preview.Added, second.Skipped);
        Assert.Equal(0, target.App.ImportExcel(target.Session, second.Id).Added);
        Assert.Equal(historyBefore + 1, target.Store.ReadExport(DateTimeOffset.UtcNow).History.Count);
        var roundTrip = Export(target.App, target.Session, "roundtrip.xlsx");
        var third = Ledger("third"); var again = third.App.PreviewExcelImport(third.Session, roundTrip);
        Assert.Empty(again.Issues); third.App.ImportExcel(third.Session, again.Id);
        Assert.Equal(Hash(source.Store), Hash(third.Store));
        var loan = Assert.Single(third.App.SearchLoans(third.Session));
        Assert.Equal(4500m, third.App.GetLoanBalances(third.Session, loan.Loan.Id, new(2026, 3, 2)).Overdue);
    }

    [Fact]
    public void Template_accepts_100_members_typed_dates_and_preserves_zeroes_on_reimport()
    {
        var target = Ledger("target"); var file = Path.Combine(folder, "template.xlsx");
        target.App.SaveExcelTemplate(target.Session, file);
        Edit(file, book =>
        {
            var members = book.Worksheet("Members");
            for (var i = 1; i <= 100; i++)
            {
                members.Cell(i + 1, 2).Value = i.ToString("0000");
                members.Cell(i + 1, 3).Value = "Synthetic member " + i;
                members.Cell(i + 1, 4).Value = new DateTime(2024, 1, 1);
            }
        });
        var preview = target.App.PreviewExcelImport(target.Session, file);
        Assert.Empty(preview.Issues); Assert.Equal(100, preview.Added);
        target.App.ImportExcel(target.Session, preview.Id);
        Assert.Equal(100, target.App.SearchMembers(target.Session).Count);
        Assert.Equal("0001", target.App.SearchMembers(target.Session, "0001").Single().MemberId);
        Assert.All(target.Store.GetMembers(), m => Assert.Equal(MembershipFrequency.Yearly, m.Terms.Frequency));
        Assert.Equal(0, target.App.PreviewExcelImport(target.Session, file).Added);
        Assert.Throws<IOException>(() => target.App.SaveExcelTemplate(target.Session, file));
    }

    [Fact]
    public void Old_export_without_savings_order_preserves_allocations_and_unallocated_deposits()
    {
        var source = Ledger("source"); Seed(source.App, source.Session);
        var member = source.App.SaveMember(source.Session, null, "0018", "Arun Patel", new(2024, 1, 1));
        var account = source.App.OpenSavingsAccount(source.Session, member.Id, new(2026, 1, 1));
        source.App.RecordSavingsTransaction(source.Session, Guid.NewGuid(), account.Id, new(2026, 1, 10), SavingsTransactionKind.Deposit, 50, "before assignment");
        var policy = source.App.GetSavingsPolicies(source.Session).Single();
        source.App.EnrollSavings(source.Session, account.Id, policy.SchemeId, new(2026, 1, 1));
        source.App.RecordSavingsTransaction(source.Session, Guid.NewGuid(), account.Id, new(2026, 2, 10), SavingsTransactionKind.Deposit, 200, "after assignment");
        var file = Export(source.App, source.Session);
        Edit(file, book =>
        {
            foreach (var name in new[] { "Savings accounts", "Savings policies", "Savings enrollments", "Savings transactions" })
                book.Worksheet(name).Column(Cell(book, name, "Entry order").Address.ColumnNumber).Delete();
            var meta = book.Worksheet("Export information");
            meta.RowsUsed().Single(r => r.Cell(1).GetString() == "Workbook format").Delete();
        });
        var target = Ledger("target"); var preview = target.App.PreviewExcelImport(target.Session, file);
        Assert.Empty(preview.Issues); target.App.ImportExcel(target.Session, preview.Id);
        var saved = target.App.GetMemberSavings(target.Session, member.Id, new(2026, 2, 11));
        Assert.Equal(250m, saved.Balance); Assert.Empty(saved.Transactions[0].Allocations);
        Assert.Equal(20000, Assert.Single(saved.Transactions[1].Allocations).AmountPaise);
        Assert.Equal(0, target.App.PreviewExcelImport(target.Session, file).Added);
    }

    [Theory]
    [InlineData("numeric-member")]
    [InlineData("date")]
    [InlineData("formula")]
    [InlineData("missing-member")]
    [InlineData("missing-assessment")]
    [InlineData("dues-overpayment")]
    [InlineData("loan-allocation")]
    [InlineData("loan-amount")]
    [InlineData("savings-balance")]
    [InlineData("savings-allocation")]
    [InlineData("savings-order")]
    [InlineData("duplicate-member")]
    [InlineData("future-version")]
    [InlineData("unknown-sheet")]
    [InlineData("unknown-column")]
    [InlineData("fractional-paisa")]
    [InlineData("savings-overdraft")]
    [InlineData("future-savings")]
    public void Invalid_workbook_never_writes_any_records(string problem)
    {
        var source = Ledger("source"); Seed(source.App, source.Session); var file = Export(source.App, source.Session);
        Edit(file, b =>
        {
            switch (problem)
            {
                case "numeric-member": Cell(b, "Members", "Member ID").Value = 12; break;
                case "date": Cell(b, "Members", "Joining date").Value = "31/02/2026"; break;
                case "formula": Cell(b, "Dues payments", "Paid INR").FormulaA1 = "600+1"; break;
                case "missing-member": Cell(b, "Loans", "Internal member ID").Value = Guid.NewGuid().ToString(); break;
                case "missing-assessment": Cell(b, "Dues payments", "Assessment ID").Value = Guid.NewGuid().ToString(); break;
                case "dues-overpayment": Cell(b, "Dues payments", "Paid INR").Value = 1200.01; break;
                case "loan-allocation": Cell(b, "Loan allocations", "Interest INR").Value = "0.00"; break;
                case "loan-amount": Cell(b, "Loan entries", "Amount INR").Value = "1.00"; break;
                case "savings-balance": Cell(b, "Savings accounts", "Posted balance INR").Value = "451.00"; break;
                case "savings-allocation": Cell(b, "Savings allocations", "Allocated INR").Value = "1.00"; break;
                case "savings-order": Cell(b, "Savings accounts", "Entry order").Value = "999"; break;
                case "duplicate-member": b.Worksheet("Members").Row(2).CopyTo(b.Worksheet("Members").Row(3)); break;
                case "future-version": b.Worksheet("Export information").RowsUsed().Single(r => r.Cell(1).GetString() == "Schema version").Cell(2).Value = "999"; break;
                case "unknown-sheet": b.AddWorksheet("Opening balances").Cell(1, 1).Value = "Unrecognized money"; break;
                case "unknown-column": b.Worksheet("Members").Cell(1, 10).Value = "Opening savings"; b.Worksheet("Members").Cell(2, 10).Value = 500; break;
                case "fractional-paisa": Cell(b, "Dues payments", "Paid INR").Value = "600.001"; break;
                case "savings-overdraft": Cell(b, "Savings transactions", "Amount INR", 4).Value = "700.00"; break;
                case "future-savings": Cell(b, "Savings transactions", "Effective date", 4).Value = "2099-01-01"; break;
            }
        });
        var target = Ledger("target"); var bytes = File.ReadAllBytes(target.Path);
        var preview = target.App.PreviewExcelImport(target.Session, file);
        Assert.NotEmpty(preview.Issues); Assert.False(preview.CanImport);
        Assert.Throws<LedgerException>(() => target.App.ImportExcel(target.Session, preview.Id));
        Assert.Equal(bytes, File.ReadAllBytes(target.Path));
    }

    [Fact]
    public void Conflicts_are_blocked_and_an_existing_member_is_not_overwritten()
    {
        var ledger = Ledger("target"); Seed(ledger.App, ledger.Session); var file = Export(ledger.App, ledger.Session);
        Edit(file, b => Cell(b, "Members", "Full name").Value = "Changed in workbook");
        var before = Hash(ledger.Store); var preview = ledger.App.PreviewExcelImport(ledger.Session, file);
        Assert.Contains(preview.Issues, i => i.Message.Contains("conflicts")); Assert.Equal(before, Hash(ledger.Store));
    }

    [Fact]
    public void Preview_is_session_bound_cancellable_and_uses_the_reviewed_content()
    {
        var source = Ledger("source"); Seed(source.App, source.Session); var file = Export(source.App, source.Session);
        var target = Ledger("target"); var preview = target.App.PreviewExcelImport(target.Session, file);
        var other = target.App.SignIn("admin", Password);
        Assert.Throws<LedgerException>(() => target.App.ImportExcel(other, preview.Id));
        target.App.CancelExcelImport(target.Session, preview.Id);
        Assert.Throws<LedgerException>(() => target.App.ImportExcel(target.Session, preview.Id));
        preview = target.App.PreviewExcelImport(target.Session, file);
        Edit(file, b => Cell(b, "Members", "Full name").Value = "Edited after preview");
        target.App.ImportExcel(target.Session, preview.Id);
        Assert.Equal("Meera Shah", Assert.Single(target.Store.GetMembers()).FullName);
    }

    [Fact]
    public void Changed_ledger_and_staff_access_are_rejected()
    {
        var source = Ledger("source"); Seed(source.App, source.Session); var file = Export(source.App, source.Session);
        var target = Ledger("target"); var preview = target.App.PreviewExcelImport(target.Session, file);
        target.App.SaveMember(target.Session, null, "0099", "Local addition", new(2024, 1, 1));
        var before = Hash(target.Store);
        Assert.Throws<LedgerException>(() => target.App.ImportExcel(target.Session, preview.Id)); Assert.Equal(before, Hash(target.Store));
        target.App.CreateStaff(target.Session, "staff", Password); var staff = target.App.SignIn("staff", Password);
        Assert.Throws<LedgerException>(() => target.App.PreviewExcelImport(staff, file));
        Assert.Throws<LedgerException>(() => target.App.SaveExcelTemplate(staff, Path.Combine(folder, "staff.xlsx")));
        Assert.Throws<LedgerException>(() => target.App.ImportExcel(staff, preview.Id));
    }

    [Fact]
    public void Database_failure_rolls_back_the_whole_import_and_keeps_a_safety_backup()
    {
        var source = Ledger("source"); Seed(source.App, source.Session); var file = Export(source.App, source.Session);
        var target = Ledger("target"); var preview = target.App.PreviewExcelImport(target.Session, file);
        using (var db = new SqliteConnection($"Data Source={target.Path};Pooling=False"))
        {
            db.Open(); using var command = db.CreateCommand();
            command.CommandText = "CREATE TRIGGER reject_import BEFORE INSERT ON loans BEGIN SELECT RAISE(ABORT,'synthetic storage failure'); END;";
            command.ExecuteNonQuery();
        }
        var before = Hash(target.Store); var history = target.Store.ReadExport(DateTimeOffset.UtcNow).History.Count;
        Assert.Throws<SqliteException>(() => target.App.ImportExcel(target.Session, preview.Id));
        Assert.Equal(before, Hash(target.Store)); Assert.Empty(target.Store.GetMembers());
        Assert.Equal(history, target.Store.ReadExport(DateTimeOffset.UtcNow).History.Count);
        Assert.Single(Directory.GetFiles(Path.Combine(Path.GetDirectoryName(target.Path)!, "BeforeImport")));
        Assert.NotEqual(Guid.Empty, target.App.SignIn("admin", Password));
    }

    [Fact]
    public void Import_adds_members_to_an_existing_ledger_without_losing_history()
    {
        var target = Ledger("target"); Seed(target.App, target.Session);
        var existing = target.Store.ReadExport(DateTimeOffset.UtcNow);
        var source = Ledger("source"); source.App.SaveMember(source.Session, null, "0099", "New member", new(2024, 1, 1));
        var file = Export(source.App, source.Session);
        var preview = target.App.PreviewExcelImport(target.Session, file);
        Assert.Empty(preview.Issues); Assert.Equal(1, preview.Added);
        target.App.ImportExcel(target.Session, preview.Id);
        var result = target.Store.ReadExport(DateTimeOffset.UtcNow);
        Assert.Equal(2, result.Members.Count);
        Assert.Equal(ExcelImportRules.Fingerprint(existing), ExcelImportRules.Fingerprint(result with { Members = result.Members.Where(m => m.MemberId != "0099").ToArray() }));
        Assert.Equal(existing.History.Count + 1, result.History.Count);
    }

    [Fact]
    public void Reusing_a_member_number_with_a_different_internal_id_blocks_import()
    {
        var source = Ledger("source"); source.App.SaveMember(source.Session, null, "0012", "Imported name", new(2024, 1, 1));
        var target = Ledger("target"); target.App.SaveMember(target.Session, null, "0012", "Existing name", new(2024, 1, 1));
        var before = Hash(target.Store);
        var preview = target.App.PreviewExcelImport(target.Session, Export(source.App, source.Session));
        Assert.False(preview.CanImport); Assert.Contains(preview.Issues, i => i.Message.Contains("different internal ID"));
        Assert.Equal(before, Hash(target.Store));
    }

    [Fact]
    public void Expired_preview_cannot_commit()
    {
        var source = Ledger("source"); Seed(source.App, source.Session);
        var target = Ledger("target"); var clock = new ImportClock();
        var app = new LedgerApplication(target.Store, new ExcelLedgerExporter(), clock);
        var session = app.SignIn("admin", Password);
        var preview = app.PreviewExcelImport(session, Export(source.App, source.Session));
        Assert.True(preview.CanImport);
        clock.Now += TimeSpan.FromMinutes(31);
        Assert.Throws<LedgerException>(() => app.ImportExcel(session, preview.Id));
        Assert.Empty(target.Store.GetMembers());
    }

    private sealed class ImportClock : TimeProvider
    {
        public DateTimeOffset Now = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    public void Dispose() { SqliteConnection.ClearAllPools(); Directory.Delete(folder, true); }
}
