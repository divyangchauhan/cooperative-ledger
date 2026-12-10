using System.Windows;
using CooperativeLedger.Application;

namespace CooperativeLedger.Desktop;

public partial class ExcelImportWindow : Window
{
    private readonly LedgerApplication ledger;
    private readonly Guid session;
    private readonly ExcelImportPreview preview;
    private bool importing;
    public ExcelImportReceipt? Receipt { get; private set; }
    public ExcelImportWindow(LedgerApplication ledger, Guid session, ExcelImportPreview preview)
    {
        this.ledger = ledger; this.session = session; this.preview = preview;
        InitializeComponent();
        ImportSource.Text = $"File: {preview.FileName}\nSource society: {(string.IsNullOrWhiteSpace(preview.SourceSociety) ? "Not specified" : preview.SourceSociety)}\nImport into: {preview.TargetSociety}";
        ImportCounts.ItemsSource = preview.Counts; ImportBalances.ItemsSource = preview.Balances; ImportErrors.ItemsSource = preview.Issues;
        ImportConfirm.IsEnabled = preview.CanImport;
        ImportSummary.Text = preview.Issues.Count > 0 ? $"{preview.Issues.Count} error(s). Fix the workbook and open it again. Nothing has been imported."
            : preview.Added == 0 ? "No new records. All supplied records are already present, or the workbook is empty."
            : $"{preview.Added} new records; {preview.Skipped} already present. Check the balances, then choose Import records.";
        ImportTabs.SelectedIndex = 1;
        if (preview.CalculationSummary.Length > 0)
        { CalculationsTab.Visibility = Visibility.Visible; CalculationDetails.Text = preview.CalculationSummary; ImportTabs.SelectedItem = CalculationsTab; }
        if (preview.Issues.Count > 0) ImportTabs.SelectedItem = ErrorsTab;
        Closing += (_, e) => { if (importing) e.Cancel = true; };
    }
    private async void Import_Click(object sender, RoutedEventArgs e)
    {
        if (!preview.CanImport || importing) return;
        importing = true; ImportConfirm.IsEnabled = ImportCancel.IsEnabled = false;
        ImportStatus.Text = "Saving safety backup and importing records...";
        try
        {
            Receipt = await Task.Run(() => ledger.ImportExcel(session, preview.Id));
            importing = false; DialogResult = true;
        }
        catch (Exception error)
        {
            ImportStatus.Text = error.Message + " Close this preview and review the workbook again.";
            importing = false; ImportCancel.IsEnabled = true;
        }
    }
}
