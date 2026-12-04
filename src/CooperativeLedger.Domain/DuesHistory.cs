namespace CooperativeLedger.Domain;

public enum UnpostedDuesIssue { None, MissingFee, OverlappingCharge }

public sealed record DuesHistoryRow(BillingPeriod BillingPeriod, DateOnly? DueDate, DuesBalance? Posted,
    long? ProposedPaise = null, UnpostedDuesIssue Issue = UnpostedDuesIssue.None)
{
    public string Period => $"{BillingPeriod.Start:dd MMM yyyy} to {BillingPeriod.End:dd MMM yyyy}";
    public decimal? Charge => Posted?.Assessed ?? (ProposedPaise is {} amount ? amount / 100m : null);
    public decimal? Paid => Posted?.Paid;
    public decimal? Outstanding => Posted?.Outstanding;
    public decimal? Overdue => Posted?.Overdue;
    public bool Pending => Posted is null || Posted.OutstandingPaise > 0;
    public string Status => Posted is {} balance
        ? balance.OutstandingPaise == 0 ? "Paid" : balance.PaidPaise > 0 ? "Part paid" : "Unpaid"
        : Issue switch { UnpostedDuesIssue.MissingFee => "Fee needed", UnpostedDuesIssue.OverlappingCharge => "Review dates", _ => "Not posted" };
}

public sealed record DuesHistorySummary(int PendingCount, int OverdueCount, long AssessedPaise, long PaidPaise,
    long OutstandingPaise, long OverduePaise, int UnpostedCount, long EstimatedPaise, int MissingFeeCount, int ReviewCount)
{
    public decimal Assessed => AssessedPaise / 100m;
    public decimal Paid => PaidPaise / 100m;
    public decimal Outstanding => OutstandingPaise / 100m;
    public decimal Overdue => OverduePaise / 100m;
    public decimal Estimated => EstimatedPaise / 100m;
    public static DuesHistorySummary From(IEnumerable<DuesHistoryRow> rows)
    {
        var all = rows.ToArray(); var posted = all.Where(r => r.Posted is not null).Select(r => r.Posted!).ToArray();
        return new(posted.Count(b => b.OutstandingPaise > 0), posted.Count(b => b.OverduePaise > 0),
            posted.Sum(b => b.Assessment.AmountPaise), posted.Sum(b => b.PaidPaise), posted.Sum(b => b.OutstandingPaise), posted.Sum(b => b.OverduePaise),
            all.Count(r => r.Posted is null), all.Sum(r => r.ProposedPaise ?? 0), all.Count(r => r.Issue == UnpostedDuesIssue.MissingFee),
            all.Count(r => r.Issue == UnpostedDuesIssue.OverlappingCharge));
    }
}
