using System.Globalization;
using System.Windows.Data;
using CooperativeLedger.Domain;

namespace CooperativeLedger.Desktop;

// Presentation only. All balances come from application operations.
public sealed record LoanRegisterRow(LoanListItem Item, LoanBalances? Balance)
{
    public LoanRecord Loan => Item.Loan;
    public string Reference => Loan.Reference;
    public string FullName => Item.FullName;
    public string MemberLabel => $"Member {Item.MemberId}";
    public string Terms => $"{Loan.RepaymentFrequency} · {Loan.AnnualRatePercent}%";
    public string Principal => DuesDisplay.Money(Loan.OriginalPrincipal);
    public bool NeedsSetup => Balance is null;
    public bool NoPostedDebt => Balance is { Principal: 0, PostedInterest: 0 };
    public string Status => NeedsSetup ? (Loan.RepaymentFrequency == LoanFrequency.Yearly || Loan.InterestPostingFrequency == LoanFrequency.Yearly ? "Yearly · register only" : "Needs setup") : NoPostedDebt ? "No posted debt" : "Active";
    public string Overdue => Balance?.Overdue > 0 ? $"{DuesDisplay.Money(Balance.Overdue)} overdue" : "";
    public override string ToString() => $"{Reference} · {Item.MemberId} · {FullName}";
}
public sealed class LoanMoney : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is decimal amount ? DuesDisplay.Money(amount) : "";
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
public sealed record LoanInstallmentRow(LoanInstallmentBalance Balance, DateOnly AsOf)
{
    public DateOnly DueDate => Balance.DueDate;
    public decimal Assessed => Balance.Assessed;
    public decimal Paid => Balance.Paid;
    public decimal Outstanding => Balance.Outstanding;
    public string Status => Outstanding == 0 ? "Paid" : (Paid > 0 ? "Part paid" : "Unpaid") + (DueDate < AsOf ? " · Overdue" : "");
    public bool Pending => Outstanding > 0;
}
public sealed record LoanActivity(LoanEntry Entry)
{
    public string Heading => $"{Entry.Date:d MMM yyyy} · {Entry.Kind switch { LoanEntryKind.Payment => "Receipt", LoanEntryKind.Interest => "Interest posted", _ => "Installment due" }} · {DuesDisplay.Money(Entry.Amount)}";
    public string Detail => Entry.Kind == LoanEntryKind.Payment
        ? $"Interest {DuesDisplay.Money(Entry.Interest)} · Installment principal {DuesDisplay.Money(Entry.Principal - Entry.ExtraPrincipal)} · Extra principal {DuesDisplay.Money(Entry.ExtraPrincipal)}"
        : Entry.Kind == LoanEntryKind.Interest ? "Posted interest. Unpaid interest does not earn interest." : "Posted installment. This is part of the debt, not an additional charge.";
    public string Reference => Entry.Reference;
}
