namespace CooperativeLedger.Domain;

public enum LoanEntryKind { Interest, Installment, Payment }
public sealed record LoanAllocation(Guid InstallmentId, long InterestPaise, long PrincipalPaise);
public sealed record LoanEntry(Guid Id, Guid LoanId, int Sequence, LoanEntryKind Kind, DateOnly Date,
    long AmountPaise, long InterestPaise, long PrincipalPaise, IReadOnlyList<LoanAllocation> Allocations, string Reference)
{
    public decimal Amount => AmountPaise / 100m;
    public decimal Interest => InterestPaise / 100m;
    public decimal Principal => PrincipalPaise / 100m;
    public decimal ExtraPrincipal => Kind == LoanEntryKind.Payment ? (PrincipalPaise - Allocations.Sum(a => a.PrincipalPaise)) / 100m : 0;
}
public sealed record LoanInstallmentBalance(LoanEntry Entry, long UnpaidInterestPaise, long UnpaidPrincipalPaise)
{
    public DateOnly DueDate => Entry.Date;
    public decimal Assessed => Entry.Amount;
    public decimal Paid => Assessed - Outstanding;
    public decimal Outstanding => (UnpaidInterestPaise + UnpaidPrincipalPaise) / 100m;
}
public sealed record LoanBalances(decimal Principal, decimal PostedInterest, decimal Overdue, IReadOnlyList<LoanInstallmentBalance> Installments);

// Pure operations for the approved monthly policy. No database, UI or clock dependency.
public sealed class MonthlyLoans
{
    public const string Policy = "monthly-principal-v1";
    private readonly LoanRecord loan;
    private readonly List<LoanEntry> entries;
    public MonthlyLoans(LoanRecord loan, IEnumerable<LoanEntry> entries)
    {
        this.loan = loan; this.entries = entries.OrderBy(e => e.Sequence).ToList();
        ValidateTerms(loan);
    }
    public static void ValidateTerms(LoanRecord loan)
    {
        if (loan.RepaymentFrequency != LoanFrequency.Monthly || loan.InterestPostingFrequency != LoanFrequency.Monthly)
            throw new LedgerException("Calculations currently support monthly repayment and monthly interest posting only.");
        var next = new DateOnly(loan.DisbursedOn.Year, loan.DisbursedOn.Month, 1).AddMonths(1);
        if (loan.FirstInstallmentOn != next || loan.AgreedInstallmentPaise is not > 0)
            throw new LedgerException("This monthly policy requires an agreed installment and a first due date on the first of the month after disbursement.");
        // A conservative full-month ceiling prevents installments that cannot cover new interest.
        if (loan.AnnualRatePercent >= 100000 || loan.AgreedInstallmentPaise <= Round(loan.OriginalPrincipalPaise * loan.AnnualRatePercent / 100m * 31 / 365))
            throw new LedgerException("The agreed installment must exceed a full month's interest. These terms require review.");
    }
    public IReadOnlyList<LoanEntry> PostThrough(DateOnly through)
    {
        if (through.Day != DateTime.DaysInMonth(through.Year, through.Month))
            throw new LedgerException("Choose a month-end date for interest posting.");
        var before = entries.Count; Advance(through.AddDays(1), closeDay: false); return entries.Skip(before).ToArray();
    }
    public IReadOnlyList<LoanEntry> Receive(Guid request, DateOnly date, long amount, string reference)
    {
        var working = new MonthlyLoans(loan, entries);
        var additions = working.ReceiveCore(request, date, amount, reference);
        entries.AddRange(additions); return additions;
    }
    private IReadOnlyList<LoanEntry> ReceiveCore(Guid request, DateOnly date, long amount, string reference)
    {
        if (request == Guid.Empty || amount <= 0 || reference.Length > 200) throw new LedgerException("Enter a positive loan payment and a reference of at most 200 characters.");
        if (entries.Any(e => e.Id == request)) throw new LedgerException("This payment request already exists.");
        if (date < loan.DisbursedOn || entries.Any(e => e.Date > date || e.Kind == LoanEntryKind.Interest && e.Date == date))
            throw new LedgerException("Receipt date: enter receipts in date order, before closing their month. Backdated corrections are not supported yet.");
        var before = entries.Count; Advance(date, closeDay: false);
        var remaining = amount; var allocated = new List<LoanAllocation>();
        foreach (var installment in Balances(date).Installments.OrderBy(i => i.DueDate))
        {
            var interest = Math.Min(remaining, installment.UnpaidInterestPaise); remaining -= interest;
            var principal = Math.Min(remaining, installment.UnpaidPrincipalPaise); remaining -= principal;
            if (interest + principal > 0) allocated.Add(new(installment.Entry.Id, interest, principal));
        }
        var paidInterest = allocated.Sum(a => a.InterestPaise);
        var paidPrincipal = amount - paidInterest;
        if (paidPrincipal > PrincipalAt(date)) throw new LedgerException(loan.AnnualRatePercent == 0
            ? "The payment exceeds the remaining principal. This loan has a zero interest rate; reduce the payment amount."
            : "The payment exceeds the principal and due interest. Unposted interest must be posted before final settlement.");
        entries.Add(new(request, loan.Id, entries.Count + 1, LoanEntryKind.Payment, date, amount, paidInterest, paidPrincipal, allocated, reference));
        return entries.Skip(before).ToArray();
    }
    public LoanBalances Balances(DateOnly asOf)
    {
        var relevant = entries.Where(e => e.Date <= asOf).ToArray();
        var allocations = relevant.Where(e => e.Kind == LoanEntryKind.Payment).SelectMany(e => e.Allocations).ToArray();
        var installments = relevant.Where(e => e.Kind == LoanEntryKind.Installment).Select(e => new LoanInstallmentBalance(e,
            e.InterestPaise - allocations.Where(a => a.InstallmentId == e.Id).Sum(a => a.InterestPaise),
            e.PrincipalPaise - allocations.Where(a => a.InstallmentId == e.Id).Sum(a => a.PrincipalPaise))).ToArray();
        return new(asOf < loan.DisbursedOn ? 0 : PrincipalAt(asOf) / 100m,
            (relevant.Where(e => e.Kind == LoanEntryKind.Interest).Sum(e => e.AmountPaise) - relevant.Where(e => e.Kind == LoanEntryKind.Payment).Sum(e => e.InterestPaise)) / 100m,
            installments.Where(i => i.DueDate < asOf).Sum(i => i.Outstanding), installments);
    }
    private long PrincipalAt(DateOnly date) => loan.OriginalPrincipalPaise - entries.Where(e => e.Kind == LoanEntryKind.Payment && e.Date <= date).Sum(e => e.PrincipalPaise);
    private static long Round(decimal paise) => checked((long)decimal.Round(paise, 0, MidpointRounding.AwayFromZero));
    private void Advance(DateOnly through, bool closeDay)
    {
        var month = new DateOnly(loan.DisbursedOn.Year, loan.DisbursedOn.Month, 1);
        while (month <= through)
        {
            if (month >= loan.FirstInstallmentOn && !entries.Any(e => e.Kind == LoanEntryKind.Installment && e.Date == month))
            {
                var priorEnd = month.AddDays(-1);
                var interest = entries.SingleOrDefault(e => e.Kind == LoanEntryKind.Interest && e.Date == priorEnd)?.AmountPaise ?? 0;
                var prior = Balances(month);
                var availablePrincipal = PrincipalAt(month) - prior.Installments.Sum(i => i.UnpaidPrincipalPaise);
                var principal = Math.Min(Math.Max(0, availablePrincipal), loan.AgreedInstallmentPaise!.Value - interest);
                if (interest + principal > 0) Add(LoanEntryKind.Installment, month, interest, principal);
            }
            var end = month.AddDays(DateTime.DaysInMonth(month.Year, month.Month) - 1);
            if ((end < through || closeDay && end == through) && !entries.Any(e => e.Kind == LoanEntryKind.Interest && e.Date == end))
            {
                decimal principalDays = 0;
                for (var day = month < loan.DisbursedOn ? loan.DisbursedOn : month; day <= end; day = day.AddDays(1))
                    principalDays += PrincipalAt(day);
                Add(LoanEntryKind.Interest, end, Round(principalDays * loan.AnnualRatePercent / 100m / (DateTime.IsLeapYear(month.Year) ? 366 : 365)), 0);
            }
            month = month.AddMonths(1);
        }
    }
    private void Add(LoanEntryKind kind, DateOnly date, long interest, long principal)
        => entries.Add(new(Guid.NewGuid(), loan.Id, entries.Count + 1, kind, date, checked(interest + principal), interest, principal, [], ""));

    public static void ValidateHistory(LoanRecord loan, IReadOnlyList<LoanEntry> history)
    {
        var accepted = new List<LoanEntry>();
        foreach (var entry in history.OrderBy(e => e.Sequence))
        {
            if (entry.Id == Guid.Empty || entry.LoanId != loan.Id || entry.Sequence != accepted.Count + 1 || accepted.Any(e => e.Id == entry.Id))
                throw new LedgerException("The loan history contains an invalid record identity or sequence.");
            var engine = new MonthlyLoans(loan, accepted);
            IReadOnlyList<LoanEntry> expected;
            if (entry.Kind == LoanEntryKind.Payment) expected = engine.Receive(entry.Id, entry.Date, entry.AmountPaise, entry.Reference);
            else
            {
                engine.Advance(entry.Date, entry.Kind == LoanEntryKind.Interest);
                expected = engine.entries.Skip(accepted.Count).ToArray();
            }
            if (expected.Count != 1 || expected[0].Kind != entry.Kind || expected[0].Date != entry.Date || expected[0].AmountPaise != entry.AmountPaise
                || expected[0].InterestPaise != entry.InterestPaise || expected[0].PrincipalPaise != entry.PrincipalPaise
                || expected[0].Reference != entry.Reference || !expected[0].Allocations.SequenceEqual(entry.Allocations))
                throw new LedgerException("The loan history does not match its approved calculation rules.");
            accepted.Add(entry);
        }
    }
}
