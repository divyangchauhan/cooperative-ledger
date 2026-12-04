using CooperativeLedger.Domain;

namespace CooperativeLedger.Tests;

public sealed class MonthlyLoanTests
{
    private static LoanRecord Loan(DateOnly? disbursed = null, long principal = 10000000, decimal rate = 12m, long installment = 500000)
    {
        var date = disbursed ?? new DateOnly(2026, 1, 1);
        return new(Guid.NewGuid(), Guid.NewGuid(), "0001", principal, rate, date, date, LoanFrequency.Monthly, LoanFrequency.Monthly,
            new DateOnly(date.Year, date.Month, 1).AddMonths(1), installment, "", MonthlyLoans.Policy, DateTimeOffset.UtcNow);
    }
    [Fact]
    public void Approved_example_late_partial_and_extra_payments_match_independent_amounts()
    {
        var loan = Loan(); var entries = new List<LoanEntry>();
        entries.AddRange(new MonthlyLoans(loan, entries).PostThrough(new(2026, 1, 31)));
        Assert.Equal(101918, entries.Single(e => e.Kind == LoanEntryKind.Interest).AmountPaise);
        Assert.Equal(5000, new MonthlyLoans(loan, entries).Balances(new(2026, 2, 2)).Overdue);
        entries.AddRange(new MonthlyLoans(loan, entries).Receive(Guid.NewGuid(), new(2026, 2, 10), 500000, "late"));
        Assert.Equal(101918, entries[^1].InterestPaise); Assert.Equal(398082, entries[^1].PrincipalPaise);
        Assert.Equal(96019.18m, new MonthlyLoans(loan, entries).Balances(new(2026, 2, 10)).Principal);
        entries.AddRange(new MonthlyLoans(loan, entries).Receive(Guid.NewGuid(), new(2026, 3, 1), 50000, "partial"));
        Assert.Equal(89568, entries.Single(e => e.Kind == LoanEntryKind.Interest && e.Date.Month == 2).AmountPaise);
        Assert.Equal(0, entries[^1].PrincipalPaise);
        var partial = new MonthlyLoans(loan, entries).Balances(new(2026, 3, 2));
        Assert.Equal(395.68m, partial.PostedInterest); Assert.Equal(4500, partial.Overdue); Assert.Equal(96019.18m, partial.Principal);
        entries.AddRange(new MonthlyLoans(loan, entries).Receive(Guid.NewGuid(), new(2026, 3, 15), 1450000, "extra"));
        Assert.Equal(39568, entries[^1].InterestPaise); Assert.Equal(1410432, entries[^1].PrincipalPaise); Assert.Equal(10000, entries[^1].ExtraPrincipal);
        var extra = new MonthlyLoans(loan, entries).Balances(new(2026, 3, 15));
        Assert.Equal(81914.86m, extra.Principal); Assert.Equal(0, extra.PostedInterest); Assert.Equal(0, extra.Overdue);
        entries.AddRange(new MonthlyLoans(loan, entries).Receive(Guid.NewGuid(), new(2026, 4, 1), 500000, "next"));
        Assert.Equal(89978, entries.Single(e => e.Kind == LoanEntryKind.Interest && e.Date.Month == 3).AmountPaise);
        Assert.Equal(410022, entries[^1].PrincipalPaise); Assert.Equal(77814.64m, new MonthlyLoans(loan, entries).Balances(new(2026, 4, 1)).Principal);
        MonthlyLoans.ValidateHistory(loan, entries);
    }
    [Theory]
    [InlineData(2027, 28, 92055)]
    [InlineData(2028, 29, 95082)]
    public void February_uses_actual_days_and_calendar_year_denominator(int year, int days, long expected)
    {
        var loan = Loan(new(year, 2, 1));
        var interest = new MonthlyLoans(loan, []).PostThrough(new(year, 2, days)).Single(e => e.Kind == LoanEntryKind.Interest);
        Assert.Equal(expected, interest.AmountPaise);
    }
    [Fact]
    public void Leap_year_principal_prepayment_benefits_its_effective_day()
    {
        var loan = Loan(new(2028, 2, 1)); var engine = new MonthlyLoans(loan, []);
        engine.Receive(Guid.NewGuid(), new(2028, 2, 15), 1000000, "extra");
        Assert.Equal(90164, engine.PostThrough(new(2028, 2, 29)).Single(e => e.Kind == LoanEntryKind.Interest).AmountPaise);
    }
    [Fact]
    public void Year_boundary_uses_each_year_and_rounds_month_once_with_half_paisa_up()
    {
        var loan = Loan(new(2027, 12, 31), principal: 18250, rate: 1, installment: 1000);
        var engine = new MonthlyLoans(loan, []);
        Assert.Equal(1, engine.PostThrough(new(2027, 12, 31)).Single(e => e.Kind == LoanEntryKind.Interest).AmountPaise); // 0.5 paisa
        Assert.Equal(15, engine.PostThrough(new(2028, 1, 31)).Single(e => e.Kind == LoanEntryKind.Interest).AmountPaise); // 15.45765 paisa, not daily rounding
    }
    [Fact]
    public void Oldest_installments_are_paid_first_and_partial_principal_stays_open()
    {
        var loan = Loan(rate: 0, principal: 100000, installment: 10000); var engine = new MonthlyLoans(loan, []);
        var additions = engine.Receive(Guid.NewGuid(), new(2026, 4, 10), 15000, "partial arrears");
        var payment = additions.Last(); Assert.Equal(2, payment.Allocations.Count);
        Assert.Equal(10000, payment.Allocations[0].PrincipalPaise); Assert.Equal(5000, payment.Allocations[1].PrincipalPaise);
        var balances = engine.Balances(new(2026, 4, 10)); Assert.Equal(150, balances.Overdue);
        Assert.Equal(new decimal[] { 0, 50, 100 }, balances.Installments.Select(i => i.Outstanding));
        Assert.Equal(850, balances.Principal);
    }
    [Fact]
    public void Receipts_on_month_end_reduce_that_days_interest_and_closed_months_reject_backdating()
    {
        var loan = Loan(); var engine = new MonthlyLoans(loan, []);
        engine.Receive(Guid.NewGuid(), new(2026, 1, 31), 10000000, "principal payoff");
        var posted = engine.PostThrough(new(2026, 1, 31));
        Assert.Equal(98630, posted.Single(e => e.Kind == LoanEntryKind.Interest).AmountPaise);
        Assert.Equal(98630, posted.Single(e => e.Kind == LoanEntryKind.Installment).AmountPaise);
        Assert.Throws<LedgerException>(() => engine.Receive(Guid.NewGuid(), new(2026, 1, 31), 1, "too late"));
        engine.Receive(Guid.NewGuid(), new(2026, 2, 1), 98630, "final interest");
        Assert.Equal(0, engine.Balances(new(2026, 2, 1)).Principal); Assert.Equal(0, engine.Balances(new(2026, 2, 1)).PostedInterest);
    }
    [Theory]
    [InlineData(0, 2027, 12, 213809, 1213809)]
    [InlineData(1000000, 2027, 10, 1514, 1001514)]
    public void Extra_principal_keeps_installments_and_shortens_term_with_exact_final_payment(long extra, int year, int month, long final, long totalInterest)
    {
        var loan = Loan(); var engine = new MonthlyLoans(loan, []); var all = new List<LoanEntry>();
        all.AddRange(engine.Receive(Guid.NewGuid(), new(2026, 2, 10), 500000, "late"));
        all.AddRange(engine.Receive(Guid.NewGuid(), new(2026, 3, 1), 50000, "partial"));
        all.AddRange(engine.Receive(Guid.NewGuid(), new(2026, 3, 15), 450000 + extra, "arrears and extra"));
        var due = new DateOnly(2026, 4, 1); long lastPayment = 0;
        while (engine.Balances(due).Principal > 0 || engine.Balances(due).PostedInterest > 0)
        {
            Assert.True(due.Year < 2030);
            all.AddRange(engine.PostThrough(due.AddDays(-1)));
            lastPayment = (long)(engine.Balances(due).Installments.Single(i => i.DueDate == due).Outstanding * 100m);
            all.AddRange(engine.Receive(Guid.NewGuid(), due, lastPayment, "regular"));
            if (engine.Balances(due).Principal == 0 && engine.Balances(due).PostedInterest == 0) break;
            Assert.Equal(500000, lastPayment); due = due.AddMonths(1);
        }
        Assert.Equal(new DateOnly(year, month, 1), due); Assert.Equal(final, lastPayment);
        Assert.Equal(totalInterest, all.Where(e => e.Kind == LoanEntryKind.Interest).Sum(e => e.AmountPaise));
    }
    [Fact]
    public void Posting_retries_are_empty_and_overpayments_do_not_persist()
    {
        var loan = Loan(); var engine = new MonthlyLoans(loan, []);
        engine.PostThrough(new(2026, 1, 31)); Assert.Empty(engine.PostThrough(new(2026, 1, 31)));
        Assert.Throws<LedgerException>(() => new MonthlyLoans(loan, []).Receive(Guid.NewGuid(), new(2026, 1, 1), 10000001, "excess"));
        Assert.Throws<LedgerException>(() => new MonthlyLoans(loan with { AgreedInstallmentPaise = 100 }, []));
        Assert.Throws<LedgerException>(() => new MonthlyLoans(loan with { RepaymentFrequency = LoanFrequency.Yearly }, []));
    }
}
