using System.IO;
using System.Windows;
using CooperativeLedger.Application;
using CooperativeLedger.Infrastructure;
using CooperativeLedger.Domain;
using Microsoft.Data.Sqlite;
using Microsoft.Win32;

namespace CooperativeLedger.Desktop;

public partial class App : System.Windows.Application
{
    private FileStream? directoryLease;
    private LedgerFolder? selectedFolder;
    private LedgerLocation? locations;
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            string dataDirectory;
            if (e.Args.Length == 2 && e.Args[0] == "--data-dir")
            {
                dataDirectory = Path.GetFullPath(e.Args[1]);
                Directory.CreateDirectory(dataDirectory);
                try { directoryLease = new FileStream(Path.Combine(dataDirectory, "ledger.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
                catch (IOException)
                {
                    MessageBox.Show("This data folder is already in use or unavailable. Close the other Cooperative Ledger window or check the drive.", "Cooperative Ledger");
                    Shutdown(); return;
                }
            }
            else
            {
                if (e.Args.Length != 0 && (e.Args.Length != 2 || e.Args[0] != "--profile-dir"))
                    throw new ArgumentException("Usage: CooperativeLedger.Desktop.exe [--data-dir <folder> | --profile-dir <isolated settings folder>]");
                locations = LedgerLocation.ForCurrentUser(e.Args.Length == 2 ? e.Args[1] : null);
                string? remembered = null;
                string? error = null;
                try
                {
                    remembered = locations.ReadRememberedDirectory();
                    if (remembered is not null) selectedFolder = locations.Open(remembered);
                }
                catch (Exception unavailable) when (unavailable is LedgerException or IOException or UnauthorizedAccessException or ArgumentException)
                { error = unavailable.Message; }
                if (selectedFolder is null)
                {
                    var chooser = new LedgerLocationWindow(locations, remembered, error);
                    if (chooser.ShowDialog() != true) { Shutdown(); return; }
                    selectedFolder = chooser.SelectedFolder!;
                }
                dataDirectory = selectedFolder.DirectoryPath;
            }
            var databasePath = Path.Combine(dataDirectory, "ledger.sqlite");
            SqliteLedgerStore store;
            try { store = selectedFolder is { IsNew: false } ? SqliteLedgerStore.OpenExisting(databasePath) : new SqliteLedgerStore(databasePath); }
            catch (Exception error) when (error is LedgerException or SqliteException)
            {
                if (MessageBox.Show("The current ledger could not be opened.\n\n" + error.Message +
                    "\n\nWould you like to recover from a backup? The current file will be kept as a safety copy.",
                    "Recover ledger", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
                { Shutdown(1); return; }
                var chooser = new OpenFileDialog { Title = "Choose a backup to recover", Filter = "Ledger backup (*.sqlite)|*.sqlite|All files (*.*)|*.*" };
                if (chooser.ShowDialog() != true) { Shutdown(1); return; }
                if (MessageBox.Show("Recover using this backup?\n\n" + chooser.FileName + "\n\nYou will sign in with an account from the backup.",
                    "Confirm recovery", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
                { Shutdown(1); return; }
                var receipt = SqliteLedgerStore.RecoverUnavailableDatabase(databasePath, chooser.FileName);
                MessageBox.Show("Recovered the backup. The previous file is saved at:\n\n" + receipt.PreviousDatabasePath, "Recovery complete");
                store = new SqliteLedgerStore(databasePath);
            }
            var application = new LedgerApplication(store, new ExcelLedgerExporter());
            if (selectedFolder is not null) locations!.Remember(selectedFolder);
            MainWindow = new MainWindow(application, dataDirectory, locations is null ? null : ChooseAnotherLedger);
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            MainWindow.Show();
        }
        catch (Exception error)
        {
            MessageBox.Show("Cooperative Ledger could not open.\n\n" + error.Message,
                "Unable to open ledger", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    private void ChooseAnotherLedger()
    {
        // Available only on the signed-out screen. Keep the current folder leased
        // until a different ledger has opened and its preference has been saved.
        var previous = MainWindow;
        var chooser = new LedgerLocationWindow(locations!, selectedFolder!.DirectoryPath, null);
        if (chooser.ShowDialog() != true) return;
        var candidate = chooser.SelectedFolder!;
        try
        {
            var store = candidate.IsNew ? new SqliteLedgerStore(candidate.DatabasePath) : SqliteLedgerStore.OpenExisting(candidate.DatabasePath);
            var next = new MainWindow(new LedgerApplication(store, new ExcelLedgerExporter()), candidate.DirectoryPath, ChooseAnotherLedger);
            locations!.Remember(candidate);
            MainWindow = next;
            previous.Close();
            selectedFolder.Dispose();
            selectedFolder = candidate;
            next.Show();
        }
        catch (Exception error)
        {
            candidate.Dispose();
            MessageBox.Show(previous, "The selected ledger could not be opened. Your current ledger is still selected.\n\n" + error.Message, "Unable to open ledger");
        }
    }
    protected override void OnExit(ExitEventArgs e)
    {
        directoryLease?.Dispose();
        selectedFolder?.Dispose();
        base.OnExit(e);
    }
}
