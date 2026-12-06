using System.Text.Json;
using ClosedXML.Excel;
using CooperativeLedger.Application;
using CooperativeLedger.Domain;
using CooperativeLedger.Infrastructure;
using Microsoft.Data.Sqlite;

namespace CooperativeLedger.Tests;

public sealed class SavingsTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "SavingsTests", Guid.NewGuid().ToString("N"));
    private string Database => Path.Combine(folder, "ledger.sqlite");
    private readonly SqliteLedgerStore store;
    private readonly LedgerApplication app;
    private readonly Guid admin;
    private readonly Member member;
    private readonly SavingsAccount account;
    private readonly SavingsPolicy policy;
    public SavingsTests()
    {
        store = new(Database); app = new(store, new ExcelLedgerExporter(), new SavingsClock());
        app.Setup("Synthetic savings society", "admin", "synthetic-password"); admin = app.SignIn("admin", "synthetic-password");
        member = app.SaveMember(admin, null, "0001", "Sample member", new(2025, 1, 1));
        account = app.OpenSavingsAccount(admin, member.Id, new(2026, 1, 1));
        policy = app.SaveSavingsPolicy(admin, null, "Monthly savings", new(2026, 1, 1), 200, 10, 4);
        app.EnrollSavings(admin, account.Id, policy.SchemeId, new(2026, 1, 1));
    }
    private SavingsTransaction Deposit(int month, int day, decimal amount) => app.RecordSavingsTransaction(admin, Guid.NewGuid(), account.Id, new(2026, month, day), SavingsTransactionKind.Deposit, amount, "synthetic");
    private MemberSavings View(int month, int day) => app.GetMemberSavings(admin, member.Id, new(2026, month, day));
    private void Example()
    {
        Deposit(1, 10, 100); Deposit(2, 10, 500);
        app.RecordSavingsTransaction(admin, Guid.NewGuid(), account.Id, new(2026, 2, 11), SavingsTransactionKind.Withdrawal, 150, "withdrawal");
    }
    [Fact]
    public void Approved_example_carries_arrears_prepays_future_month_and_keeps_contributions_paid_after_withdrawal()
    {
        Deposit(1, 10, 100);
        Assert.Equal(100, View(1, 10).Balance); Assert.Equal(100, View(1, 10).Pending); Assert.Equal(0, View(1, 10).Overdue);
        Assert.Equal(100, View(1, 11).Overdue); Assert.Equal(300, View(2, 1).Pending);
        var deposit = Deposit(2, 10, 500);
        Assert.Equal(new long[] { 10000, 20000, 20000 }, deposit.Allocations.Select(a => a.AmountPaise));
        Assert.Equal(new[] { new DateOnly(2026,1,1), new(2026,2,1), new(2026,3,1) }, deposit.Allocations.Select(a => a.Month));
        Assert.Equal(600, View(2, 10).Balance); Assert.Equal(0, View(2, 10).Pending); Assert.Equal(200, View(2, 10).Prepaid);
        app.RecordSavingsTransaction(admin, Guid.NewGuid(), account.Id, new(2026, 2, 11), SavingsTransactionKind.Withdrawal, 150, "withdrawal");
        Assert.Equal(450, View(2, 11).Balance); Assert.Equal(0, View(2, 11).Pending);
        Assert.All(View(3, 1).Contributions, c => Assert.Equal(200, c.Paid));
        Assert.Equal(200, View(4, 1).Pending); Assert.Equal(450, View(4, 1).Balance);
        Assert.Equal(100, View(1, 31).Balance); Assert.Equal(100, View(1, 31).Pending);
    }
    [Fact]
    public void Withdraw_all_funds_does_not_reopen_months_and_extra_deposit_advances_again()
    {
        Deposit(1, 1, 600);
        app.RecordSavingsTransaction(admin, Guid.NewGuid(), account.Id, new(2026, 1, 2), SavingsTransactionKind.Withdrawal, 600, "all");
        Assert.Equal(0, View(1, 2).Balance); Assert.Equal(400, View(1, 2).Prepaid);
        var extra = Deposit(1, 3, 50); Assert.Equal(new DateOnly(2026,4,1), Assert.Single(extra.Allocations).Month);
        Assert.Equal(150, View(4, 1).Pending); Assert.Equal(50, View(4, 1).Balance);
    }
    [Fact]
    public void Invalid_transactions_are_atomic_and_retries_are_idempotent()
    {
        var id = Guid.NewGuid();
        app.RecordSavingsTransaction(admin,id,account.Id,new(2026,1,10),SavingsTransactionKind.Deposit,200,"receipt");
        var before = store.ReadExport(DateTimeOffset.UtcNow);
        app.RecordSavingsTransaction(admin,id,account.Id,new(2026,1,10),SavingsTransactionKind.Deposit,200,"receipt");
        Assert.Throws<LedgerException>(() => app.RecordSavingsTransaction(admin,id,account.Id,new(2026,1,10),SavingsTransactionKind.Deposit,201,"receipt"));
        Assert.Throws<LedgerException>(() => app.RecordSavingsTransaction(admin,Guid.NewGuid(),account.Id,new(2026,1,11),SavingsTransactionKind.Withdrawal,201,"excess"));
        Assert.Throws<LedgerException>(() => Deposit(1,9,100));
        Assert.Throws<LedgerException>(() => Deposit(1,11,0.001m));
        Assert.Throws<LedgerException>(() => app.RecordSavingsTransaction(admin,Guid.NewGuid(),account.Id,new(2026,12,7),SavingsTransactionKind.Deposit,1,"future"));
        Assert.Equal(before.History.Count,store.ReadExport(DateTimeOffset.UtcNow).History.Count);
        Assert.Single(View(1,31).Transactions);
    }
    [Fact]
    public void Deposits_without_a_scheme_are_not_reallocated_when_enrolling_later()
    {
        var other = app.SaveMember(admin,null,"0002","Other",new(2026,1,1)); var otherAccount = app.OpenSavingsAccount(admin,other.Id,new(2026,1,1));
        var deposit = app.RecordSavingsTransaction(admin,Guid.NewGuid(),otherAccount.Id,new(2026,1,2),SavingsTransactionKind.Deposit,500,"before enrollment");
        Assert.Empty(deposit.Allocations);
        app.EnrollSavings(admin,otherAccount.Id,policy.SchemeId,new(2026,2,1));
        var view = app.GetMemberSavings(admin,other.Id,new(2026,2,1)); Assert.Equal(500,view.Balance); Assert.Equal(200,view.Pending);
        Assert.Equal(0,View(2,1).Balance);
    }
    [Fact]
    public void Future_policy_versions_preserve_existing_allocations_and_rate_precision()
    {
        var future = new DateOnly(2027, 1, 1);
        var changed = app.SaveSavingsPolicy(admin,policy.SchemeId,"ignored rename",future,300,20,4.125m);
        Assert.Equal(policy.Name,changed.Name); Assert.Equal(4.125m,changed.AnnualRatePercent);
        Deposit(1,1,2600);
        var entry = store.GetSavings().Transactions.Single();
        Assert.Equal(13,entry.Allocations.Count); Assert.Equal(20000,entry.Allocations.Last().AmountPaise);
        Assert.Equal(changed.Id,entry.Allocations.Last().PolicyId);
        var january = app.GetMemberSavings(admin,member.Id,future).Contributions.Last();
        Assert.Equal(300,january.Required); Assert.Equal(100,january.Pending);
        Assert.Throws<LedgerException>(()=>app.SaveSavingsPolicy(admin,policy.SchemeId,policy.Name,future,400,20,5));
        Assert.Throws<LedgerException>(()=>app.SaveSavingsPolicy(admin,policy.SchemeId,policy.Name,new(2026,2,1),300,20,5));
    }
    [Fact]
    public void Scheme_changes_cannot_reprice_prepaid_future_months()
    {
        var next = new DateOnly(2027,1,1);
        Deposit(1,1,4000);
        Assert.Throws<LedgerException>(()=>app.SaveSavingsPolicy(admin,policy.SchemeId,policy.Name,next,300,20,5));
        Assert.Single(app.GetSavingsPolicies(admin));
    }
    [Fact]
    public void Staff_can_deposit_and_withdraw_but_cannot_change_policies_or_enrollments()
    {
        app.CreateStaff(admin,"staff","synthetic-staff"); var staff = app.SignIn("staff","synthetic-staff");
        app.RecordSavingsTransaction(staff,Guid.NewGuid(),account.Id,new(2026,1,1),SavingsTransactionKind.Deposit,200,"staff");
        app.RecordSavingsTransaction(staff,Guid.NewGuid(),account.Id,new(2026,1,2),SavingsTransactionKind.Withdrawal,50,"staff");
        Assert.Equal(150,app.GetMemberDetails(staff,member.Id,new(2026,1,2)).Savings.Balance);
        Assert.Throws<LedgerException>(()=>app.SaveSavingsPolicy(staff,null,"forbidden",new(2026,1,1),200,10,4));
        Assert.Throws<LedgerException>(()=>app.EnrollSavings(staff,account.Id,policy.SchemeId,new(2026,1,1)));
        app.SignOut(staff); Assert.Throws<LedgerException>(()=>app.GetMemberSavings(staff,member.Id,new(2026,1,1)));
    }
    [Fact]
    public void Balance_history_round_trips_through_backup_restart_and_complete_excel()
    {
        Example(); var backup = Path.Combine(folder,"backup.sqlite"); app.Backup(admin,backup);
        Deposit(3,1,123); app.Restore(admin,backup);
        var reopened = new LedgerApplication(new SqliteLedgerStore(Database),new ExcelLedgerExporter()); var token = reopened.SignIn("admin","synthetic-password");
        Assert.Equal(450,reopened.GetMemberSavings(token,member.Id,new(2026,2,11)).Balance);
        Assert.Equal(200,reopened.GetMemberSavings(token,member.Id,new(2026,2,11)).Prepaid);
        var path = Path.Combine(folder,"export.xlsx"); reopened.ExportExcel(token,path); using var workbook = new XLWorkbook(path);
        Assert.Equal("0001",workbook.Worksheet("Savings accounts").Cell("C2").GetString());
        Assert.Equal("450.00",workbook.Worksheet("Savings accounts").Cell("E2").GetString());
        Assert.Equal(4,workbook.Worksheet("Savings transactions").RowsUsed().Count());
        Assert.Equal(5,workbook.Worksheet("Savings allocations").RowsUsed().Count());
        Assert.Equal("4",workbook.Worksheet("Savings policies").Cell("G2").GetString());
    }
    [Fact]
    public void Backup_rejects_tampered_allocations_without_replacing_live_data()
    {
        Example(); var backup = Path.Combine(folder,"tampered.sqlite"); app.Backup(admin,backup);
        using(var db = new SqliteConnection($"Data Source={backup};Pooling=False"))
        {
            db.Open(); using var command = db.CreateCommand();
            command.CommandText = "UPDATE savings_entries SET payload=json_set(payload,'$.Transaction.Allocations[0].AmountPaise',1) WHERE json_extract(payload,'$.Transaction.Kind')=0";
            command.ExecuteNonQuery();
        }
        Assert.Throws<LedgerException>(()=>app.Restore(admin,backup)); Assert.Equal(450,View(2,11).Balance);
    }
    [Fact]
    public void Schema_four_upgrade_retains_records_and_safety_copy()
    {
        var path = Path.Combine(folder,"old.sqlite"); app.Backup(admin,path);
        using(var db = new SqliteConnection($"Data Source={path};Pooling=False"))
        { db.Open(); using var command = db.CreateCommand(); command.CommandText="DROP TABLE savings_entries; PRAGMA user_version=4;"; command.ExecuteNonQuery(); }
        var bytes = File.ReadAllBytes(path); app.Restore(admin,path);
        Assert.Equal(bytes,File.ReadAllBytes(path)); Assert.Empty(new SqliteLedgerStore(Database).GetSavings().Accounts);
        _ = new SqliteLedgerStore(path); Assert.Single(Directory.GetFiles(Path.Combine(folder,"BeforeUpgrade"),"schema-4-*.sqlite"));
    }
    [Fact]
    public void Savings_reads_do_not_post_interest_or_change_history_and_new_members_are_yearly()
    {
        Example(); var before = store.ReadExport(DateTimeOffset.UtcNow);
        _ = View(12,31); _ = app.GetMemberDetails(admin,member.Id,new(2026,12,31));
        Assert.Equal(before.History.Count,store.ReadExport(DateTimeOffset.UtcNow).History.Count);
        Assert.Equal(MembershipFrequency.Yearly,member.Terms.Frequency);
        Assert.Throws<LedgerException>(()=>app.SaveMember(admin,member.Id,member.MemberId,member.FullName,new(2026,2,1),member.Revision));
    }
    [Fact]
    public void Global_policy_exists_before_members_and_is_shared_without_copying_terms()
    {
        var globalStore = new SqliteLedgerStore(Path.Combine(folder,"global.sqlite"));
        var global = new LedgerApplication(globalStore,new ExcelLedgerExporter(),new SavingsClock());
        global.Setup("Global policies", "admin", "synthetic-password"); var token = global.SignIn("admin","synthetic-password");
        var shared = global.SaveSavingsPolicy(token,null,"Society savings",new(2026,1,1),200,10,4);
        Assert.Empty(global.SearchMembers(token)); Assert.Single(global.GetSavingsPolicies(token));
        var first = global.SaveMember(token,null,"001","First member",new(2026,1,1));
        var second = global.SaveMember(token,null,"002","Second member",new(2026,1,1));
        var firstAccount = global.OpenSavingsAccount(token,first.Id,new(2026,1,1));
        var secondAccount = global.OpenSavingsAccount(token,second.Id,new(2026,1,1));
        global.EnrollSavings(token,firstAccount.Id,shared.SchemeId,new(2026,1,1));
        global.EnrollSavings(token,secondAccount.Id,shared.SchemeId,new(2026,2,1));
        Assert.Single(global.GetSavingsPolicies(token));
        Assert.All(globalStore.GetSavings().Enrollments,e=>Assert.Equal(shared.SchemeId,e.SchemeId));
        global.RecordSavingsTransaction(token,Guid.NewGuid(),firstAccount.Id,new(2026,1,10),SavingsTransactionKind.Deposit,200,"first member only");
        Assert.Equal(200,global.GetMemberSavings(token,first.Id,new(2026,2,1)).Balance);
        Assert.Equal(0,global.GetMemberSavings(token,second.Id,new(2026,2,1)).Balance);
        var updated = global.SaveSavingsPolicy(token,shared.SchemeId,shared.Name,new(2027,1,1),300,20,5);
        foreach(var memberId in new[] { first.Id, second.Id })
        {
            var before = global.GetMemberSavings(token,memberId,new(2026,12,1));
            var after = global.GetMemberSavings(token,memberId,new(2027,1,1));
            Assert.Equal(shared.Id,before.Policy!.Id); Assert.Equal(updated.Id,after.Policy!.Id);
            Assert.Equal(300,after.Contributions.Last().Required);
        }
    }
    public void Dispose() => Directory.Delete(folder,true);
    private sealed class SavingsClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026,12,6,12,0,0,TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
