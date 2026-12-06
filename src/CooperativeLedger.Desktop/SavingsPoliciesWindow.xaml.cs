using System.Windows;
using System.Windows.Controls;
using CooperativeLedger.Application;
using CooperativeLedger.Domain;

namespace CooperativeLedger.Desktop;

public partial class SavingsPoliciesWindow : Window
{
    private readonly LedgerApplication ledger;
    private readonly Guid session;
    public SavingsPoliciesWindow(LedgerApplication ledger, Guid session)
    {
        this.ledger = ledger; this.session = session; InitializeComponent();
        SavingsPolicyActions.Visibility = ledger.CurrentAccount(session).Role == StaffRole.Administrator ? Visibility.Visible : Visibility.Collapsed;
        Refresh();
    }
    private void Refresh()
    {
        var selected = (SavingsPolicies.SelectedItem as SavingsPolicy)?.SchemeId;
        var policies = ledger.GetSavingsPolicies(session).OrderBy(p => p.Name).ThenByDescending(p => p.EffectiveMonth).ToArray();
        SavingsPolicies.ItemsSource = policies;
        SavingsPolicies.SelectedItem = policies.FirstOrDefault(p => p.SchemeId == selected) ?? policies.FirstOrDefault();
        PolicyStatus.Text = policies.Length == 0 ? "No policies yet. An administrator can create the society's first savings policy."
            : $"{policies.Select(p => p.SchemeId).Distinct().Count()} shared policies. Assign an available policy from a member's savings account.";
    }
    private void Create_Click(object sender, RoutedEventArgs e) => Edit(null);
    private void Change_Click(object sender, RoutedEventArgs e)
    {
        if (SavingsPolicies.SelectedItem is not SavingsPolicy selected) { PolicyStatus.Text = "Select a policy to change."; return; }
        Edit(ledger.GetSavingsPolicies(session).Where(p => p.SchemeId == selected.SchemeId).MaxBy(p => p.EffectiveMonth));
    }
    private void Edit(SavingsPolicy? selected)
    {
        TextBox name = null!, amount = null!, day = null!, rate = null!; DatePicker month = null!;
        var form = new LedgerForm(this, selected is null ? "Create savings policy" : "Change savings policy", "Save savings policy", () =>
        {
            if (!int.TryParse(day.Text, out var due)) throw new LedgerException("Enter a due day from 1 to 28.");
            ledger.SaveSavingsPolicy(session, selected?.SchemeId, name.Text, LedgerForm.Required(month), LedgerForm.Amount(amount), due, LedgerForm.Amount(rate));
        });
        form.Context("Shared policy for the society");
        form.Hint("Every member assigned to this policy follows the same dated terms. Creating a policy does not assign members. Due days 1 to 28 are supported; enter the due day explicitly.");
        name = form.Text("Policy name", selected?.Name ?? ""); name.IsReadOnly = selected is not null;
        month = form.Date("Effective month, choose day 1", selected is null ? SavingsBook.Month(DateOnly.FromDateTime(DateTime.Today)) : SavingsBook.Month(DateOnly.FromDateTime(DateTime.Today)).AddMonths(1));
        amount = form.Text("Monthly contribution INR", (selected?.MonthlyAmount ?? 200).ToString("0.00"));
        day = form.Text("Due day", selected?.DueDay.ToString() ?? ""); rate = form.Text("Annual savings rate %", (selected?.AnnualRatePercent ?? 4).ToString());
        form.Hint("Changes apply to all assigned members from a future month after all paid or prepaid contributions. Earlier terms remain unchanged. Interest posting is not enabled.");
        if (form.ShowDialog() == true) { Refresh(); PolicyStatus.Text = "Savings policy saved for the society. Members can be assigned from their savings accounts."; }
    }
}
