using System.Text.Json;
using CooperativeLedger.Domain;

namespace CooperativeLedger.Infrastructure;

// Owns location preferences and filesystem rules, independently of WPF.
public sealed class LedgerLocation
{
    private readonly string settingsPath;
    private readonly string[] excludedRoots;
    public string PreviousDirectory { get; }
    public bool HasPreviousLedger => File.Exists(Path.Combine(PreviousDirectory, "ledger.sqlite"));

    public LedgerLocation(string profileDirectory, string previousDirectory, IEnumerable<string> excludedRoots)
    {
        settingsPath = Path.Combine(Path.GetFullPath(profileDirectory), "ledger-location.json");
        PreviousDirectory = Path.GetFullPath(previousDirectory);
        this.excludedRoots = excludedRoots.Where(p => !string.IsNullOrWhiteSpace(p)).Select(Path.GetFullPath).ToArray();
    }

    public static LedgerLocation ForCurrentUser(string? isolatedProfile = null)
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var profile = isolatedProfile ?? Path.Combine(local, "CooperativeLedger");
        return new(profile, isolatedProfile is null ? profile : Path.Combine(profile, "previous-ledger"),
            new[] { Path.GetDirectoryName(local)!, roaming, AppContext.BaseDirectory,
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                Environment.GetFolderPath(Environment.SpecialFolder.Windows) }
            .Concat(new[] { "OneDrive", "OneDriveConsumer", "OneDriveCommercial" }
                .Select(name => Environment.GetEnvironmentVariable(name) ?? "")));
    }

    public string? ReadRememberedDirectory()
    {
        if (!File.Exists(settingsPath)) return null;
        try
        {
            var saved = JsonSerializer.Deserialize<Preference>(File.ReadAllText(settingsPath));
            if (string.IsNullOrWhiteSpace(saved?.Directory)) throw new JsonException();
            return Path.GetFullPath(saved.Directory);
        }
        catch (Exception error) when (error is JsonException or ArgumentException or NotSupportedException)
        { throw new LedgerException("The saved ledger location could not be read. Choose the existing ledger folder again."); }
    }

    public void Remember(LedgerFolder folder)
    {
        if (!File.Exists(folder.DatabasePath)) throw new LedgerException("The ledger file was not found. Its location was not saved.");
        Directory.CreateDirectory(Path.GetDirectoryName(settingsPath)!);
        var temporary = settingsPath + $".{Guid.NewGuid():N}.tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(new Preference(folder.DirectoryPath)));
            File.Move(temporary, settingsPath, overwrite: true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    public string ValidateDirectory(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path))
            throw new LedgerException("Choose a folder using its full path.");
        path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        if (path.StartsWith(@"\\", StringComparison.Ordinal) || new DriveInfo(Path.GetPathRoot(path)!).DriveType != DriveType.Fixed)
            throw new LedgerException("Choose a folder on a local fixed drive. Network and removable drives can hold backups, but not the active ledger.");
        if (excludedRoots.Any(root => Contains(root, path) || Contains(path, root)))
            throw new LedgerException("Choose a local folder outside AppData, Windows, the app installation and cloud-synchronized folders.");
        // Do not allow a junction or symbolic link to bypass the location rules.
        for (var current = new DirectoryInfo(path); current is not null; current = current.Parent)
            if (current.Exists && (current.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new LedgerException("Choose a local folder without symbolic links, junctions or cloud placeholders.");
        return path;
    }

    private static bool Contains(string root, string path)
    {
        root = Path.TrimEndingDirectorySeparator(root);
        return string.Equals(root, path, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    public LedgerFolder Create(string path)
    {
        path = ValidateDirectory(path);
        Directory.CreateDirectory(path);
        var folder = LedgerFolder.Acquire(path, isNew: true);
        try
        {
            if (Directory.EnumerateFileSystemEntries(path).Any(p => !string.Equals(Path.GetFileName(p), "ledger.lock", StringComparison.OrdinalIgnoreCase)))
                throw new LedgerException("Choose an empty folder for a new ledger. To use existing records, choose Open an existing ledger.");
            return folder;
        }
        catch { folder.Dispose(); throw; }
    }

    public LedgerFolder Open(string path)
    {
        path = ValidateDirectory(path);
        if (!File.Exists(Path.Combine(path, "ledger.sqlite")))
            throw new LedgerException("The ledger file was not found. Connect the drive or choose the folder containing ledger.sqlite.");
        var folder = LedgerFolder.Acquire(path, isNew: false);
        if (File.Exists(folder.DatabasePath)) return folder;
        folder.Dispose();
        throw new LedgerException("The ledger file was not found. No replacement was created.");
    }

    public LedgerFolder CopyPrevious(string destination)
    {
        if (!HasPreviousLedger) throw new LedgerException("The previous ledger was not found. No replacement was created.");
        using var source = LedgerFolder.Acquire(PreviousDirectory, isNew: false);
        var target = Create(destination);
        try
        {
            SqliteLedgerStore.CopyForMigration(source.DatabasePath, target.DatabasePath);
            target.IsNew = false;
            return target;
        }
        catch { target.Dispose(); throw; }
    }

    private sealed record Preference(string Directory);
}

public sealed class LedgerFolder : IDisposable
{
    private readonly FileStream lease;
    public string DirectoryPath { get; }
    public string DatabasePath => Path.Combine(DirectoryPath, "ledger.sqlite");
    public bool IsNew { get; internal set; }
    private LedgerFolder(string path, bool isNew, FileStream lease)
    { DirectoryPath = path; IsNew = isNew; this.lease = lease; }

    internal static LedgerFolder Acquire(string path, bool isNew)
    {
        try { return new(path, isNew, new FileStream(Path.Combine(path, "ledger.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None)); }
        catch (IOException)
        { throw new LedgerException("This ledger folder is already in use or unavailable. Close the other Cooperative Ledger window or check the drive."); }
    }
    public void Dispose() => lease.Dispose();
}
