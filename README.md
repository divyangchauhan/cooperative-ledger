# Cooperative Ledger

A Windows desktop ledger for a small housing cooperative society in India. Staff work offline on one computer. Members do not sign in.

## Available in this increment

- Set up a society and local administrator. Create staff accounts, reset staff passwords and change your own password.
- Create, edit and search members by Member ID or name. Member IDs remain text, including leading zeros. IDs are unique after trimming whitespace and ignoring case; internal record identities stay fixed when a Member ID changes.
- Set each member's membership dates, monthly or yearly frequency, and calendar or anniversary billing. Configure dated fees, calculate and post charges, and record partial payments. Repeating charge generation preserves the existing charge.
- Save a complete SQLite backup to a chosen folder or removable drive. Restore a validated backup as an administrator, with a retained copy of the previous database.
- Export society details, members, fee policies, dues assessments, payments, staff and change history to Excel. Password hashes stay out of Excel. Exports split large tables across worksheets. Excel does not need to be installed.

Loans, historical Excel import, late fees and printable statements remain planned. Their requirements and unresolved financial rules are in [the foundation spec](docs/specs/desktop-foundation.md). No payment allocation preview or in-app Excel importer is required.

## Membership dues

Under Membership dues, an administrator adds a fee policy with an effective date, monthly and yearly amounts, calendar due day and partial-period policy. No society fee amount is prefilled. Policies apply to billing periods starting on or after their effective date. Existing charges keep their recorded amount, due date and calculation rules.

If no policy covers the selected period, the screen shows the required effective date and disables Calculate charge and Post charge. Staff must sign in as administrator to configure fees first. For example, December 2026 calendar billing requires a policy effective on or before 1 December 2026. Calculate charge previews an amount; Post charge adds the assessment to the ledger.

Select a member and use Membership dates to set the inclusive start and optional end date, frequency and billing basis. Calendar periods are calendar months or years. Their due day defaults to 1 in the first month of the period. A day beyond that month's length uses its last day. Anniversary periods start on the member's monthly or yearly anniversary and are due at that period's start. Shorter months use their last day, with later anniversaries returning to the original day.

FullPeriod charges the full fee for any active part of the period. Prorated uses the actual active days divided by the period's calendar days, including the first and last active days. The final charge rounds to the nearest paisa, with half a paisa rounding up. [Worked examples and rules](docs/specs/membership-dues.md) describe the calculation.

Choose a date within the desired period, calculate the charge and post it. Posting again returns the existing assessment. Changes to membership dates cannot create overlapping charges. Select a posted charge to record a full or partial payment; the remaining balance stays open. Overdue means the unpaid amount after its due date, without a late fee. The balance date limits which payments contribute to the displayed balance. This increment posts one member and period at a time; it has no automatic billing job.

Use **Year and past dues** to see the selected member's monthly or yearly history through the balance date. Choose All years or a period start year, and use Pending only to hide paid periods. The view shows the number of unpaid and overdue posted periods, assessed/paid totals, outstanding and overdue amounts. A year filter also shows unpaid balances from earlier years so they are not forgotten. Anniversary periods belong to the year in which they start.

Periods without a posted charge appear as Not posted, with an estimate based on the current membership dates and applicable fee policy. They do not contribute to posted totals. Fee needed means no historical policy covers that period; Review dates means the proposed period overlaps an existing charge. Opening history does not create charges or payments. Use Open selected period to return to the main screen, where you can review and post an unposted period or record a payment against a posted charge.

## Run on Windows

Target Windows 10 and 11 on x86 and x64 computers. Windows 7 remains a compatibility goal, not a supported target: the current .NET 10 runtime cannot run there. Verify the exact Windows edition/build before rollout; a Windows 11 development run does not establish Windows 10 compatibility. See [validation](docs/validation.md) for tested environments.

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

Export all to Excel saves a readable snapshot of every implemented business record type. It is not a full restore file. Use SQLite backups to recover account credentials and settings. The workbook includes Members, Staff, Change history, Export information, Fee policies, Dues assessments and Dues payments. Stable internal IDs connect payments to their assessments. All amounts use INR with two decimal places.

Opening a foundation database upgrades it for membership billing and first saves the old file under `BeforeUpgrade`. Restoring an older foundation backup upgrades a temporary copy before replacing the live database. The original backup stays unchanged.

## Development

Use Windows and .NET SDK 10.0.404 or a later patch in that feature band. The Domain, Application and Infrastructure libraries remain independent of WPF so financial logic can be tested separately from the interface.

```powershell
.\scripts\build.ps1
.\scripts\test.ps1
.\scripts\publish.ps1
```

Each script accepts `-DotNet <path-to-dotnet.exe>` for a user-local SDK. The test script runs application tests and in-process WPF interaction checks with synthetic data. Those checks render PNG captures under `artifacts/ui`. To leave the synthetic UI open for inspection, run:

```powershell
dotnet run --project tests/CooperativeLedger.Desktop.Smoke -- --inspect
```

`publish.ps1` produces a self-contained Windows x64 ZIP. Use `-Runtime win-x86` for the 32-bit Windows build. No installer, automatic updater or release publication is included.

To test the published executable and native dialogs through Windows UI Automation, run this on an unlocked interactive desktop. The driver creates synthetic data under `artifacts/windows-ui-*`, saves screenshots, and closes its own application process.

```powershell
dotnet run --project tests/CooperativeLedger.WindowsUi -c Release -- artifacts/portable/win-x64/CooperativeLedger.Desktop.exe
```

## Design and workflow

[ADR 0002](docs/adr/0002-local-windows-desktop.md) supersedes the old cloud architecture. Domain types and application operations have no WPF dependency. Infrastructure owns SQLite and Excel output. The desktop handles interaction and calls application operations directly. There is no HTTP listener or Windows service.

The theme preserves the earlier ink `#183c34`, muted `#62736b`, paper `#f7f8f3`, line `#dce3d9` and Arial/Georgia typography. The login layout was provisional and has been replaced.

Use Linear for specs/tickets and GitHub for branches/PRs. Linear was unavailable during this increment, so the spec remains local and no tickets were created. No commits or pushes are implied by a local build.
