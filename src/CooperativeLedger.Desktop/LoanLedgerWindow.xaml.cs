using System.Windows;
using CooperativeLedger.Application;
using CooperativeLedger.Domain;

namespace CooperativeLedger.Desktop;

// Member details retains its modal shortcut. The Loans workspace hosts this same view inline.
public partial class LoanLedgerWindow : Window
{
    private readonly LoanDetailView detail;
    public DateOnly BalanceDate => detail.BalanceDate;
    public DateOnly LastViewedDate => detail.LastViewedDate;
    public LoanLedgerWindow(LedgerApplication ledger, Guid session, LoanListItem row, DateOnly? asOf = null)
    {
        InitializeComponent(); detail = new LoanDetailView(ledger, session, row, asOf); DetailHost.Content = detail;
    }
}
