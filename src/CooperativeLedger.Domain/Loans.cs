namespace CooperativeLedger.Domain;

public enum LoanFrequency { Monthly, Yearly }

public sealed record LoanRecord(Guid Id, Guid MemberId, string Reference, long OriginalPrincipalPaise,
    decimal AnnualRatePercent, DateOnly ApprovedOn, DateOnly DisbursedOn, LoanFrequency RepaymentFrequency,
    LoanFrequency InterestPostingFrequency, DateOnly? FirstInstallmentOn, long? AgreedInstallmentPaise,
    string Notes, string? CalculationRulesVersion, DateTimeOffset RecordedAt)
{
    public decimal OriginalPrincipal => OriginalPrincipalPaise / 100m;
    public decimal? AgreedInstallment => AgreedInstallmentPaise is {} amount ? amount / 100m : null;
    public string CalculationStatus => CalculationRulesVersion ?? "Rules not configured";
    public void Validate()
    {
        if (Id == Guid.Empty || MemberId == Guid.Empty || string.IsNullOrWhiteSpace(Reference) || Reference.Length > 80 || Reference.Any(char.IsControl))
            throw new LedgerException("Enter a loan reference of at most 80 characters and select a member.");
        if (OriginalPrincipalPaise <= 0 || OriginalPrincipalPaise > 100_000_000_000L)
            throw new LedgerException("Enter a positive original principal within the supported amount range.");
        if (AnnualRatePercent < 0 || decimal.Round(AnnualRatePercent, 4) != AnnualRatePercent)
            throw new LedgerException("Enter a non-negative annual rate with no more than four decimal places.");
        if (ApprovedOn > DisbursedOn) throw new LedgerException("Approval must be on or before disbursement.");
        if (!Enum.IsDefined(RepaymentFrequency) || !Enum.IsDefined(InterestPostingFrequency))
            throw new LedgerException("Choose monthly or yearly repayment and interest posting.");
        if ((FirstInstallmentOn is null) != (AgreedInstallmentPaise is null))
            throw new LedgerException("Enter both the first installment date and agreed amount, or leave both empty.");
        if (FirstInstallmentOn < DisbursedOn || AgreedInstallmentPaise is <= 0 or > 100_000_000_000L)
            throw new LedgerException("The agreed installment must be positive and its first date cannot precede disbursement.");
        if (Notes.Length > 2000) throw new LedgerException("Keep loan notes within 2,000 characters.");
        if (CalculationRulesVersion is not null && CalculationRulesVersion != MonthlyLoans.Policy) throw new LedgerException("Unsupported loan calculation rules.");
        if (CalculationRulesVersion == MonthlyLoans.Policy) MonthlyLoans.ValidateTerms(this);
    }
}

public sealed record LoanListItem(LoanRecord Loan, string MemberId, string FullName)
{
    public string Reference => Loan.Reference;
    public decimal OriginalPrincipal => Loan.OriginalPrincipal;
    public decimal AnnualRatePercent => Loan.AnnualRatePercent;
    public DateOnly DisbursedOn => Loan.DisbursedOn;
    public LoanFrequency RepaymentFrequency => Loan.RepaymentFrequency;
}
