using CooperativeLedger.Application;
using CooperativeLedger.Domain;
using CooperativeLedger.Infrastructure;

namespace CooperativeLedger.Tests;

public sealed class DuesHistoryTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "LedgerHistory", Guid.NewGuid().ToString("N"));
    private readonly LedgerApplication app;
    private readonly Guid session;
    public DuesHistoryTests()
    {
        app = new(new SqliteLedgerStore(Path.Combine(folder, "ledger.sqlite")), new ExcelLedgerExporter());
        app.Setup("Synthetic society", "admin", "synthetic-password"); session = app.SignIn("admin", "synthetic-password");
    }
    private Member Member(DateOnly start, MembershipFrequency frequency = MembershipFrequency.Monthly, BillingBasis basis = BillingBasis.Calendar, DateOnly? end = null)
        => app.SaveMember(session, null, "0012", "Asha Shah", start, membership: new(start, end, frequency, basis));
    private void Fees(DateOnly? from = null) => app.AddFeePolicy(session, from ?? new(2024, 1, 1), 100, 1200, 1, JoiningChargeMode.Prorated);

    [Fact]
    public void Whole_year_shows_twelve_periods_with_paid_partial_unpaid_and_unposted_rows()
    {
        var member = Member(new(2024, 1, 1)); Fees();
        var jan = app.GenerateDues(session, member.Id, new(2024, 1, 1));
        var feb = app.GenerateDues(session, member.Id, new(2024, 2, 1));
        app.GenerateDues(session, member.Id, new(2024, 3, 1));
        app.RecordDuesPayment(session, Guid.NewGuid(), jan.Id, new(2024, 1, 2), 100, "paid");
        app.RecordDuesPayment(session, Guid.NewGuid(), feb.Id, new(2024, 2, 2), 40, "partial");
        var rows = app.GetDuesHistory(session, member.Id, new(2024, 12, 31));
        Assert.Equal(12, rows.Count); Assert.Equal(new[] { "Paid", "Part paid", "Unpaid" }, rows.Take(3).Select(r => r.Status));
        Assert.All(rows.Skip(3), r => { Assert.Equal("Not posted", r.Status); Assert.Equal(100m, r.Charge); Assert.Null(r.Outstanding); });
        var summary = DuesHistorySummary.From(rows);
        Assert.Equal(2, summary.PendingCount); Assert.Equal(2, summary.OverdueCount);
        Assert.Equal(300m, summary.Assessed); Assert.Equal(140m, summary.Paid); Assert.Equal(160m, summary.Outstanding); Assert.Equal(160m, summary.Overdue);
        Assert.Equal(9, summary.UnpostedCount); Assert.Equal(900m, summary.Estimated);
        Assert.Equal(3, app.GetDues(session, new(2024, 12, 31)).Count); // viewing has no writes
    }

    [Fact]
    public void Multiple_yearly_dues_and_older_arrears_stay_visible()
    {
        var member = Member(new(2024, 1, 1), MembershipFrequency.Yearly); Fees();
        var old = app.GenerateDues(session, member.Id, new(2024, 1, 1));
        app.RecordDuesPayment(session, Guid.NewGuid(), old.Id, new(2024, 2, 1), 200, "partial");
        app.GenerateDues(session, member.Id, new(2025, 1, 1));
        var rows = app.GetDuesHistory(session, member.Id, new(2026, 12, 4));
        Assert.Equal(3, rows.Count); Assert.Equal(2200m, DuesHistorySummary.From(rows).Outstanding);
        var year = rows.Where(r => r.BillingPeriod.Start.Year == 2025).ToArray();
        Assert.Single(year); Assert.Equal(1200m, DuesHistorySummary.From(year).Outstanding);
        Assert.Equal(1000m, DuesHistorySummary.From(rows.Where(r => r.BillingPeriod.Start.Year < 2025)).Outstanding);
    }

    [Fact]
    public void Missing_historical_fee_is_unknown_and_never_treated_as_zero_or_paid()
    {
        var member = Member(new(2024, 1, 1)); Fees(new(2024, 3, 1));
        var rows = app.GetDuesHistory(session, member.Id, new(2024, 3, 15));
        Assert.Equal(3, rows.Count); Assert.All(rows.Take(2), r => { Assert.Equal("Fee needed", r.Status); Assert.Null(r.Charge); Assert.True(r.Pending); });
        var summary = DuesHistorySummary.From(rows); Assert.Equal(2, summary.MissingFeeCount); Assert.Equal(100m, summary.Estimated);
        Assert.Equal(0m, summary.Outstanding); Assert.Equal(3, summary.UnpostedCount);
    }

    [Fact]
    public void Anniversary_periods_follow_the_original_anchor_and_stop_at_membership_end()
    {
        var member = Member(new(2024, 1, 31), basis: BillingBasis.Anniversary, end: new(2024, 3, 10)); Fees();
        var rows = app.GetDuesHistory(session, member.Id, new(2024, 12, 31));
        Assert.Equal(2, rows.Count); Assert.Equal(new DateOnly(2024, 2, 29), rows[1].BillingPeriod.Start);
        Assert.Equal(new DateOnly(2024, 3, 30), rows[1].BillingPeriod.End);
        Assert.Equal(35.48m, rows[1].Charge); // eleven active days of thirty-one
        Assert.Equal(rows[1].BillingPeriod.Start, rows[1].DueDate);
    }

    [Fact]
    public void Date_cutoff_excludes_future_periods_and_future_payments()
    {
        var member = Member(new(2024, 1, 1)); Fees();
        var charge = app.GenerateDues(session, member.Id, new(2024, 1, 1));
        app.GenerateDues(session, member.Id, new(2024, 3, 1));
        app.RecordDuesPayment(session, Guid.NewGuid(), charge.Id, new(2024, 2, 1), 100, "later");
        var rows = app.GetDuesHistory(session, member.Id, new(2024, 1, 1));
        var row = Assert.Single(rows); Assert.Equal(0m, row.Paid); Assert.Equal(100m, row.Outstanding); Assert.Equal(0m, row.Overdue);
        Assert.Equal(0m, app.GetDuesHistory(session, member.Id, new(2024, 2, 1))[0].Outstanding);
    }

    [Fact]
    public void Changed_terms_keep_posted_history_and_flag_overlapping_proposals()
    {
        var member = Member(new(2024, 1, 1)); Fees(); var charge = app.GenerateDues(session, member.Id, new(2024, 1, 1));
        app.SetMembership(session, member.Id, member.Terms with { Frequency = MembershipFrequency.Yearly }, member.Revision);
        var rows = app.GetDuesHistory(session, member.Id, new(2024, 12, 31));
        Assert.Equal(2, rows.Count); Assert.Equal(charge, rows.Single(r => r.Posted is not null).Posted!.Assessment);
        var conflict = rows.Single(r => r.Posted is null); Assert.Equal("Review dates", conflict.Status); Assert.Null(conflict.Charge);
        Assert.Equal(100m, DuesHistorySummary.From(rows).Outstanding); Assert.Equal(1, DuesHistorySummary.From(rows).ReviewCount);
    }

    [Fact]
    public void Future_membership_has_no_periods_and_unauthorized_read_is_rejected()
    {
        var member = Member(new(2027, 1, 1));
        Assert.Empty(app.GetDuesHistory(session, member.Id, new(2026, 12, 31)));
        Assert.Throws<LedgerException>(() => app.GetDuesHistory(Guid.NewGuid(), member.Id, new(2026, 12, 31)));
    }
    public void Dispose() => Directory.Delete(folder, true);
}
