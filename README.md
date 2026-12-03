# Cooperative Ledger

A Windows desktop ledger for a small housing cooperative society in India. Staff work offline on one computer. Members do not sign in.

## Available in this increment

- Set up a society and local administrator. Create staff accounts, reset staff passwords and change your own password.
- Create, edit and search members by Member ID or name. Member IDs remain text, including leading zeros. IDs are unique after trimming whitespace and ignoring case; internal record identities stay fixed when a Member ID changes.
- Save a complete SQLite backup to a chosen folder or removable drive. Restore a validated backup as an administrator, with a retained copy of the previous database.
- Export society details, members, the staff directory and change history to Excel. Password hashes stay out of Excel. Exports split large tables across worksheets. Excel does not need to be installed.

Membership billing, loans, historical Excel import and printable statements are planned, not implemented. Their requirements and unresolved financial rules are in [the approved spec](docs/specs/desktop-foundation.md). No payment allocation preview or in-app Excel importer is required.

## Run on Windows

Target Windows 10 and 11. Windows 7 is outside this release. Verify the exact Windows edition/build before rollout; a Windows 11 development run does not establish Windows 10 compatibility. See [validation](docs/validation.md) for tested environments.

For a portable build, extract the entire distribution ZIP and run `CooperativeLedger.Desktop.exe`. Keep the files together. The distribution includes the .NET runtime and needs no internet or separate database installation. This is a portable build, not a Windows installer.

First run asks for the society name and administrator credentials. Under Accounts, create a separate staff account for daily use. Passwords require 8 to 256 characters without additional composition rules. Keep the administrator password available for staff password recovery. There is no email/password recovery service.

The application stores its database at `%LOCALAPPDATA%\CooperativeLedger\ledger.sqlite`, outside the installation folder. Updating or replacing application files preserves it. Application accounts share this Windows user profile; different Windows profiles do not automatically share the ledger. One application instance may use a data folder at a time.

For development with isolated synthetic data:

```powershell
dotnet run --project src/CooperativeLedger.Desktop -- --data-dir C:\Temp\CooperativeLedger-demo
```

Keep the active database on a local disk. Never put it on an SMB share or in a OneDrive/synchronized folder. Copies of completed backups may be stored elsewhere. Future clients will send operations to the main computer rather than open its database.

## Backup, recovery and export

Use Backup and export > Back up now, then choose a new filename on a USB drive or another destination. The app preserves existing files and shows the last successful backup. Copy backups off the computer regularly, preferably after each day's entries. Keep several dated copies. A backup sitting only beside the live database will not survive loss of that computer.

To restore, sign in as administrator and choose a backup. The app checks the database format, version and integrity before replacing live data. It keeps the previous database under `BeforeRestore` in the data folder. Successful restoration signs out all sessions. Use credentials from the restored backup afterwards.

On a replacement computer, create a temporary society/administrator, then restore the backup. The backup replaces those temporary records. If the current database is damaged and cannot open, startup offers backup recovery and retains the damaged file. This recovery path relies on access to the local Windows profile, consistent with the agreed simple local-security model.

Export all to Excel saves a readable snapshot of every implemented business record type. It is not a full restore file. Use SQLite backups to recover account credentials and settings. The first increment exports Members, Staff, Change history and Export information. Financial increments will add their posted records and reconciliation checks.

## Development

Use .NET SDK 10.0.404 or a later patch in that feature band. Windows is required to run WPF. The Domain, Application and Infrastructure libraries and their tests also run without WPF.

```powershell
.\scripts\build.ps1
.\scripts\test.ps1
.\scripts\publish.ps1
```

Each script accepts `-DotNet <path-to-dotnet.exe>` for a user-local SDK. The test script runs application tests and, on Windows, in-process WPF interaction checks with synthetic data. Those checks render PNG captures under `artifacts/ui`. To leave the synthetic UI open for inspection, run:

```powershell
dotnet run --project tests/CooperativeLedger.Desktop.Smoke -- --inspect
```

`publish.ps1` produces a self-contained Windows x64 ZIP. It also accepts `-Runtime win-arm64`; that target must be validated on ARM hardware before distribution. No installer, automatic updater or release publication is included.

## Design and workflow

[ADR 0002](docs/adr/0002-local-windows-desktop.md) supersedes the old cloud architecture. Domain types and application operations have no WPF dependency. Infrastructure owns SQLite and Excel output. The desktop handles interaction and calls application operations directly. There is no HTTP listener or Windows service.

The theme preserves the earlier ink `#183c34`, muted `#62736b`, paper `#f7f8f3`, line `#dce3d9` and Arial/Georgia typography. The login layout was provisional and has been replaced.

Use Linear for specs/tickets and GitHub for branches/PRs. Linear was unavailable during this increment, so the spec remains local and no tickets were created. No commits or pushes are implied by a local build.
