using CooperativeLedger.Domain;

namespace CooperativeLedger.Tests;

public sealed class MembershipCalculationTests
{
    private static FeePolicy Policy(decimal monthly = 310, decimal yearly = 3660, JoiningChargeMode mode = JoiningChargeMode.Prorated)
        => new(Guid.NewGuid(), new(2024, 1, 1), (long)(monthly * 100), (long)(yearly * 100), 1, mode);
    private static Member Member(DateOnly start, DateOnly? end = null, MembershipFrequency frequency = MembershipFrequency.Monthly, BillingBasis basis = BillingBasis.Calendar)
        => new(Guid.NewGuid(), "0001", "Synthetic member", start, 1, new(start, end, frequency, basis));

    [Fact]
    public void July_sixteenth_through_thirty_first_is_sixteen_of_thirty_one_days()
    {
        var quote = MembershipDues.Quote(Member(new(2024, 7, 16)), new(2024, 7, 20), [Policy()]);
        Assert.Equal(16, quote.ActiveDays); Assert.Equal(31, quote.PeriodDays); Assert.Equal(16000, quote.AmountPaise);
    }
    [Fact]
    public void Full_period_option_keeps_full_fee_for_a_midmonth_joiner()
        => Assert.Equal(31000, MembershipDues.Quote(Member(new(2024, 7, 16)), new(2024, 7, 20), [Policy(mode: JoiningChargeMode.FullPeriod)]).AmountPaise);
    [Fact]
    public void Leap_february_tenth_through_twenty_ninth_is_twenty_days()
        => Assert.Equal(20000, MembershipDues.Quote(Member(new(2024, 2, 10)), new(2024, 2, 20), [Policy(monthly: 290)]).AmountPaise);
    [Fact]
    public void Calendar_year_proration_uses_three_hundred_sixty_six_days_in_a_leap_year()
        => Assert.Equal(184000, MembershipDues.Quote(Member(new(2024, 7, 1), frequency: MembershipFrequency.Yearly), new(2024, 8, 1), [Policy()]).AmountPaise);
    [Fact]
    public void Final_charge_rounds_once_to_paisa()
        => Assert.Equal(323, MembershipDues.Quote(Member(new(2024, 7, 31)), new(2024, 7, 31), [Policy(monthly: 100)]).AmountPaise);
    [Fact]
    public void Membership_end_date_is_included_in_active_days()
        => Assert.Equal(10000, MembershipDues.Quote(Member(new(2024, 7, 1), new(2024, 7, 10)), new(2024, 7, 5), [Policy()]).AmountPaise);
    [Fact]
    public void Anniversary_months_keep_the_original_day_after_a_short_month()
    {
        var member = Member(new(2024, 1, 31), basis: BillingBasis.Anniversary);
        Assert.Equal(new BillingPeriod(new(2024, 2, 29), new(2024, 3, 30)), MembershipDues.PeriodContaining(member.Terms, new(2024, 3, 1)));
        Assert.Equal(new BillingPeriod(new(2024, 3, 31), new(2024, 4, 29)), MembershipDues.PeriodContaining(member.Terms, new(2024, 4, 1)));
    }
    [Fact]
    public void Annual_anniversary_uses_the_member_start_date()
        => Assert.Equal(new BillingPeriod(new(2025, 8, 15), new(2026, 8, 14)), MembershipDues.PeriodContaining(
            Member(new(2024, 8, 15), frequency: MembershipFrequency.Yearly, basis: BillingBasis.Anniversary).Terms, new(2026, 1, 1)));
    [Fact]
    public void Calendar_day_thirty_one_clamps_to_february_last_day()
    {
        var member = Member(new(2024, 1, 1)); var period = new BillingPeriod(new(2024, 2, 1), new(2024, 2, 29));
        Assert.Equal(new DateOnly(2024, 2, 29), MembershipDues.DueDate(member.Terms, period, Policy() with { DueDay = 31 }));
    }
    [Fact]
    public void Yearly_leap_day_anniversary_returns_to_february_twenty_ninth()
    {
        var member = Member(new(2024, 2, 29), frequency: MembershipFrequency.Yearly, basis: BillingBasis.Anniversary);
        Assert.Equal(new BillingPeriod(new(2027, 2, 28), new(2028, 2, 28)), MembershipDues.PeriodContaining(member.Terms, new(2027, 3, 1)));
        Assert.Equal(new BillingPeriod(new(2028, 2, 29), new(2029, 2, 27)), MembershipDues.PeriodContaining(member.Terms, new(2028, 3, 1)));
    }
    [Fact]
    public void Exactly_half_a_paisa_rounds_up_once()
        => Assert.Equal(1, MembershipDues.Quote(Member(new(2024, 4, 16)), new(2024, 4, 16), [Policy(monthly: 0.01m)]).AmountPaise);
    [Fact]
    public void Inactive_period_and_missing_rate_require_explicit_input()
    {
        Assert.Throws<LedgerException>(() => MembershipDues.Quote(Member(new(2024, 8, 1)), new(2024, 7, 1), [Policy()]));
        Assert.Throws<LedgerException>(() => MembershipDues.Quote(Member(new(2024, 1, 1)), new(2024, 7, 1), []));
    }
}
