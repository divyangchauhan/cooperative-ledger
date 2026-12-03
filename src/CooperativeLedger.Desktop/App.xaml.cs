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
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            var dataDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CooperativeLedger");
            if (e.Args.Length != 0)
            {
                if (e.Args.Length != 2 || e.Args[0] != "--data-dir") throw new ArgumentException("Usage: CooperativeLedger.Desktop.exe [--data-dir <folder>]");
                dataDirectory = Path.GetFullPath(e.Args[1]);
            }
            dataDirectory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(dataDirectory));
            Directory.CreateDirectory(dataDirectory);
            try { directoryLease = new FileStream(Path.Combine(dataDirectory, "ledger.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
            catch (IOException)
            {
                MessageBox.Show("This data folder is already in use or unavailable. Close the other Cooperative Ledger window or check the drive.", "Cooperative Ledger");
                Shutdown(); return;
            }
            var databasePath = Path.Combine(dataDirectory, "ledger.sqlite");
            SqliteLedgerStore store;
            try { store = new SqliteLedgerStore(databasePath); }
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
            MainWindow = new MainWindow(application, dataDirectory);
            MainWindow.Show();
        }
        catch (Exception error)
        {
            MessageBox.Show("Cooperative Ledger could not open.\n\n" + error.Message,
                "Unable to open ledger", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }
    protected override void OnExit(ExitEventArgs e)
    {
        directoryLease?.Dispose();
        base.OnExit(e);
    }
}
