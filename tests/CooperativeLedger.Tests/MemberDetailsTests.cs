using CooperativeLedger.Application;
using CooperativeLedger.Domain;
using CooperativeLedger.Infrastructure;

namespace CooperativeLedger.Tests;

public sealed class MemberDetailsTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "MemberDetails", Guid.NewGuid().ToString("N"));
    private readonly SqliteLedgerStore store;
    private readonly LedgerApplication app;
    private readonly Guid admin;
    public MemberDetailsTests()
    {
        store = new(Path.Combine(folder,"ledger.sqlite")); app = new(store,new ExcelLedgerExporter());
        app.Setup("Synthetic", "admin", "synthetic-password"); admin = app.SignIn("admin", "synthetic-password");
    }
    [Fact]
    public void Details_include_only_selected_members_dues_and_loans_without_writing_records()
    {
        var member = app.SaveMember(admin, null, "001", "Asha Shah", new(2024,7,16),
            membership: new(new(2024,7,16), null, MembershipFrequency.Monthly, BillingBasis.Calendar));
        var other = app.SaveMember(admin, null, "0012", "Asha Shah Other", new(2024,7,1));
        app.AddFeePolicy(admin,new(2024,1,1),310,3660,1,JoiningChargeMode.Prorated);
        var charge = app.GenerateDues(admin,member.Id,new(2024,7,20));
        app.RecordDuesPayment(admin,Guid.NewGuid(),charge.Id,new(2024,7,21),60,"partial");
        app.GenerateDues(admin,other.Id,new(2024,7,20));
        var loan = app.RecordLoan(admin,Guid.NewGuid(),member.Id,"001",100000,12,new(2026,1,1),new(2026,1,1),LoanFrequency.Monthly,
            firstInstallmentOn:new(2026,2,1),agreedInstallment:5000);
        app.EnableMonthlyLoan(admin,loan.Id); app.PostLoanInterest(admin,loan.Id,new(2026,1,31));
        app.RecordLoan(admin,Guid.NewGuid(),other.Id,"other",900000,15,new(2026,1,1),new(2026,1,1),LoanFrequency.Yearly);
        var before = store.ReadExport(DateTimeOffset.UtcNow);
        var details = app.GetMemberDetails(admin,member.Id,new(2026,2,2));
        Assert.Equal("001",details.Member.MemberId); Assert.Equal(160,details.DuesSummary.Assessed);
        Assert.Equal(60,details.DuesSummary.Paid); Assert.Equal(100,details.DuesSummary.Outstanding); Assert.Equal(100,details.DuesSummary.Overdue);
        Assert.Equal(19,details.DuesSummary.UnpostedCount);
        var ownLoan = Assert.Single(details.Loans); Assert.Equal(loan.Id,ownLoan.Item.Loan.Id);
        Assert.Equal(100000,ownLoan.Principal); Assert.Equal(1019.18m,ownLoan.PostedInterest); Assert.Equal(5000,ownLoan.Overdue);
        Assert.Equal(new DateOnly(2026,1,31),ownLoan.InterestThrough);
        Assert.Equal(0,app.GetMemberDetails(admin,member.Id,new(2024,7,20)).DuesSummary.Paid);
        var after = store.ReadExport(DateTimeOffset.UtcNow);
        Assert.Equal(before.History.Count,after.History.Count); Assert.Equal(before.Assessments!.Count,after.Assessments!.Count);
        Assert.Equal(before.LoanEntries!.Count,after.LoanEntries!.Count);
    }
    [Fact]
    public void Unconfigured_loans_have_unknown_balances_and_future_loans_are_excluded()
    {
        var member = app.SaveMember(admin,null,"0001","Member",new(2024,1,1));
        app.RecordLoan(admin,Guid.NewGuid(),member.Id,"yearly",25000,12,new(2026,1,1),new(2026,1,1),LoanFrequency.Yearly);
        var before = app.GetMemberDetails(admin,member.Id,new(2025,12,31)); Assert.Empty(before.Loans);
        Assert.True(before.DuesSummary.MissingFeeCount > 0);
        var detail = Assert.Single(app.GetMemberDetails(admin,member.Id,new(2026,2,1)).Loans);
        Assert.Null(detail.Principal); Assert.Null(detail.PostedInterest); Assert.Null(detail.Overdue); Assert.Equal(25000,detail.OriginalPrincipal);
    }
    [Fact]
    public void Details_require_a_signed_in_session_and_existing_member()
    {
        var member = app.SaveMember(admin,null,"1","Member",new(2026,1,1));
        app.CreateStaff(admin,"staff","synthetic-staff"); var staff = app.SignIn("staff","synthetic-staff");
        Assert.Empty(app.GetMemberDetails(staff,member.Id,new(2026,1,1)).Loans);
        Assert.Throws<LedgerException>(()=>app.GetMemberDetails(staff,Guid.NewGuid(),new(2026,1,1)));
        app.SignOut(staff); Assert.Throws<LedgerException>(()=>app.GetMemberDetails(staff,member.Id,new(2026,1,1)));
    }
    public void Dispose() => Directory.Delete(folder,true);
}
