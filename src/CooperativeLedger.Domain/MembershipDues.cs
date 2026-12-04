namespace CooperativeLedger.Domain;

public enum MembershipFrequency { Monthly, Yearly }
public enum BillingBasis { Calendar, Anniversary }
public enum JoiningChargeMode { FullPeriod, Prorated }

public sealed record MembershipTerms(DateOnly StartDate, DateOnly? EndDate, MembershipFrequency Frequency, BillingBasis Basis);
public sealed record BillingPeriod(DateOnly Start, DateOnly End);
public sealed record FeePolicy(Guid Id, DateOnly EffectiveFrom, long MonthlyPaise, long YearlyPaise, int DueDay, JoiningChargeMode JoiningMode)
{
    public decimal MonthlyAmount => MonthlyPaise / 100m;
    public decimal YearlyAmount => YearlyPaise / 100m;
}
public sealed record DuesQuote(Guid MemberId, BillingPeriod Period, FeePolicy Policy, long AmountPaise, int ActiveDays, int PeriodDays)
{
    public decimal Amount => AmountPaise / 100m;
}
public sealed record DuesAssessment(Guid Id, Guid MemberId, Guid PolicyId, DateOnly PeriodStart, DateOnly PeriodEnd,
    DateOnly DueDate, long AmountPaise, string Calculation, DateTimeOffset PostedAt)
{
    public decimal Amount => AmountPaise / 100m;
}
public sealed record DuesPayment(Guid Id, Guid AssessmentId, DateOnly ReceivedOn, long AmountPaise, string Reference, DateTimeOffset PostedAt)
{
    public decimal Amount => AmountPaise / 100m;
}
public sealed record DuesBalance(DuesAssessment Assessment, string MemberId, string FullName, long PaidPaise, long OutstandingPaise, long OverduePaise)
{
    public decimal Assessed => Assessment.Amount;
    public decimal Paid => PaidPaise / 100m;
    public decimal Outstanding => OutstandingPaise / 100m;
    public decimal Overdue => OverduePaise / 100m;
    public string Period => $"{Assessment.PeriodStart:dd MMM yyyy} to {Assessment.PeriodEnd:dd MMM yyyy}";
    public DateOnly DueDate => Assessment.DueDate;
}

public static class MembershipDues
{
    public static DateOnly DueDate(MembershipTerms terms, BillingPeriod period, FeePolicy policy)
        => terms.Basis == BillingBasis.Anniversary ? period.Start
            : new(period.Start.Year, period.Start.Month, Math.Min(policy.DueDay, DateTime.DaysInMonth(period.Start.Year, period.Start.Month)));

    public static BillingPeriod PeriodContaining(MembershipTerms membership, DateOnly date)
    {
        if (date.Year is < 1900 or > 9998) throw new LedgerException("Choose a billing year between 1900 and 9998.");
        DateOnly start, next;
        if (membership.Basis == BillingBasis.Calendar)
        {
            start = membership.Frequency == MembershipFrequency.Monthly ? new(date.Year, date.Month, 1) : new(date.Year, 1, 1);
            next = membership.Frequency == MembershipFrequency.Monthly ? start.AddMonths(1) : start.AddYears(1);
        }
        else
        {
            var anchor = membership.StartDate;
            if (date < anchor) throw new LedgerException("This date is before the membership starts.");
            if (membership.Frequency == MembershipFrequency.Monthly)
            {
                var months = (date.Year - anchor.Year) * 12 + date.Month - anchor.Month;
                if (anchor.AddMonths(months) > date) months--;
                start = anchor.AddMonths(months); next = anchor.AddMonths(months + 1);
            }
            else
            {
                var years = date.Year - anchor.Year;
                if (anchor.AddYears(years) > date) years--;
                start = anchor.AddYears(years); next = anchor.AddYears(years + 1);
            }
        }
        return new(start, next.AddDays(-1));
    }

    public static DuesQuote Quote(Member member, DateOnly date, IReadOnlyList<FeePolicy> policies)
    {
        var membership = member.Terms;
        var period = PeriodContaining(membership, date);
        var start = membership.StartDate > period.Start ? membership.StartDate : period.Start;
        var end = membership.EndDate is { } last && last < period.End ? last : period.End;
        if (start > end) throw new LedgerException("The member is not active in this billing period.");
        var policy = policies.Where(p => p.EffectiveFrom <= period.Start).MaxBy(p => p.EffectiveFrom)
            ?? throw new LedgerException("Configure a fee policy effective on or before this billing period starts.");
        var days = period.End.DayNumber - period.Start.DayNumber + 1;
        var active = end.DayNumber - start.DayNumber + 1;
        var full = membership.Frequency == MembershipFrequency.Monthly ? policy.MonthlyPaise : policy.YearlyPaise;
        var amount = policy.JoiningMode == JoiningChargeMode.FullPeriod ? full
            : checked((long)decimal.Round(full * (decimal)active / days, 0, MidpointRounding.AwayFromZero));
        return new(member.Id, period, policy, amount, active, days);
    }

    public static long ToPaise(decimal amount, bool allowZero = false)
    {
        if (amount < (allowZero ? 0 : 0.01m) || amount > 1_000_000_000m || decimal.Round(amount, 2) != amount)
            throw new LedgerException("Enter an amount in rupees with no more than two decimal places.");
        return checked((long)(amount * 100m));
    }
}
