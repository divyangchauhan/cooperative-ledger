# Cooperative Ledger

A Windows desktop ledger for a small housing cooperative society in India. Staff work offline on one computer. Members do not sign in.

## Membership and savings clarification

On 6 December 2026, the owner clarified that membership fees are yearly. Monthly collections are savings deposits that build each member's own balance. New members now default to yearly membership; legacy monthly arrangements and posted records remain intact. The [savings specification](docs/specs/member-savings.md) records the approved contribution example and interest rules still awaiting confirmation. Existing dues are not converted to savings.

## Member savings

Under Savings, find a member and open their account with an opening date. Record deposits or withdrawals using their actual dates. The account balance is separate from membership fees, loan debt and pending savings contributions. Withdrawals cannot exceed available funds.

Choose Society savings policies to view the global policy list. An administrator can create a policy before any members or savings accounts exist. The initial fields are INR 200 per month and 4% annual interest, both configurable. A due day must be entered explicitly, currently from 1 to 28.

On a member's savings account, choose Assign savings policy, select from Available savings policies and enter the first full contribution month. The form shows the terms for that month. Members reference the same shared policy rather than receiving separate copies. Dated policy changes apply to all assigned members while preserving earlier allocations. Deposits made before assignment remain unallocated savings.

Deposits cover the oldest unpaid month first and prepay later months. Withdrawals do not reopen fulfilled contributions. Monthly contributions shows required, paid and pending amounts, including prepaid future periods. Select a transaction to inspect the months its deposit fulfilled. The balance date limits which transactions contribute to the displayed balance and contribution fulfillment.

Changed scheme terms start in a future month after any paid or prepaid months, preserving earlier allocations. Enter receipts and withdrawals in date order. Backdated corrections, reversals, scheme transfers, enrollment closure and month-end due days 29 to 31 are not implemented. Opening a screen creates no transactions.

Interest rates are stored, but interest calculation and crediting remain disabled pending approved calculation and posting rules. The savings screen explicitly states this. Member details includes a Savings tab and a shortcut back to the selected account.

Full backups and Excel exports include savings accounts, dated policies, enrollments, deposits, withdrawals and contribution allocations. Synthetic verification uses a separate data directory.

## Available in this increment

- Set up a society and local administrator. Create staff accounts, reset staff passwords and change your own password.
- Create, edit and search members by Member ID or name. Member IDs remain text, including leading zeros. IDs are unique after trimming whitespace and ignoring case; internal record identities stay fixed when a Member ID changes.
- Set each member's membership dates, monthly or yearly frequency, and calendar or anniversary billing. Configure dated fees, calculate and post charges, and record partial payments. Repeating charge generation preserves the existing charge.
- Record approved, disbursed loans and search by loan reference, Member ID or name. Preserve original principal, fixed approved rate and repayment terms.
- Save a complete SQLite backup to a chosen folder or removable drive. Restore a validated backup as an administrator, with a retained copy of the previous database.
- Export society details, members, fee policies, dues assessments, payments, loan records, staff and change history to Excel. Password hashes stay out of Excel. Exports split large tables across worksheets. Excel does not need to be installed.

Administrators can import the app's Excel exports or a simplified template containing member details, monthly loans, EMI payments and savings transactions. Each format has its own import and save-template buttons. Imports show record counts, errors and per-member totals before adding records. Identical records are skipped and conflicts block the import. See [the Excel import contract](docs/specs/excel-import.md).

Yearly loan calculations, arbitrary spreadsheet migration, opening balances, late fees and printable statements remain planned. Their requirements and unresolved financial rules are in [the foundation spec](docs/specs/desktop-foundation.md).

## Membership dues

The dues workspace uses layout A from the membership prototype. Find a member by name or Member ID in the left list. The right side shows all-year posted unpaid, overdue and paid totals, then the member's posted charges and unposted periods together. Filter by period start year or Pending only. Earlier unpaid amounts remain visible when filtering a year.

Select a period to work below the table. For an unposted period, Calculate charge shows the amount and due date before Post charge becomes available. For a posted unpaid period, enter the amount, payment date and reference in the inline form and choose Record payment. The form shows the remaining amount after all receipts even when the table displays an earlier balance date. Paid periods cannot receive another payment. At smaller window heights, scroll the right pane to reach the form; the member list stays visible.

Double-click a member in the Members register to open Member details. Enter or View details opens the same window. It shows joining and membership dates, billing settings, dues totals, all past dues periods, and that member's loans. Choose a balance date and Refresh member details to inspect earlier posted balances. Unposted dues and loans without enabled calculations remain clearly marked. Opening details does not post any charges.

In Member details, select a dues period and choose Open membership dues to continue with that member and period selected. Under Loans, select a loan to see its approved terms and notes, then double-click it or choose Open selected loan for installments, interest and payments. Returning from the loan ledger refreshes the member overview.

Under Membership dues, an administrator adds a fee policy with an effective date, monthly and yearly amounts, calendar due day and partial-period policy. No society fee amount is prefilled. Policies apply to billing periods starting on or after their effective date. Existing charges keep their recorded amount, due date and calculation rules.

If no policy covers the selected period, the screen shows the required effective date and disables Calculate charge and Post charge. Staff must sign in as administrator to configure fees first. For example, December 2026 calendar billing requires a policy effective on or before 1 December 2026. Calculate charge previews an amount; Post charge adds the assessment to the ledger.

Select a member and use Membership dates to set the inclusive start and optional end date, frequency and billing basis. Calendar periods are calendar months or years. Their due day defaults to 1 in the first month of the period. A day beyond that month's length uses its last day. Anniversary periods start on the member's monthly or yearly anniversary and are due at that period's start. Shorter months use their last day, with later anniversaries returning to the original day.

FullPeriod charges the full fee for any active part of the period. Prorated uses the actual active days divided by the period's calendar days, including the first and last active days. The final charge rounds to the nearest paisa, with half a paisa rounding up. [Worked examples and rules](docs/specs/membership-dues.md) describe the calculation.

Choose a date within the desired period, calculate the charge and post it. Posting again returns the existing assessment. Changes to membership dates cannot create overlapping charges. Select a posted charge to record a full or partial payment; the remaining balance stays open. Overdue means the unpaid amount after its due date, without a late fee. The balance date limits which payments contribute to the displayed balance. This increment posts one member and period at a time; it has no automatic billing job.

Use **Year and past dues** to see the selected member's monthly or yearly history through the balance date. Choose All years or a period start year, and use Pending only to hide paid periods. The view shows the number of unpaid and overdue posted periods, assessed/paid totals, outstanding and overdue amounts. A year filter also shows unpaid balances from earlier years so they are not forgotten. Anniversary periods belong to the year in which they start.

Periods without a posted charge appear as Not posted, with an estimate based on the current membership dates and applicable fee policy. They do not contribute to posted totals. Fee needed means no historical policy covers that period; Review dates means the proposed period overlaps an existing charge. Opening history does not create charges or payments. Use Open selected period to return to the main screen, where you can review and post an unposted period or record a payment against a posted charge.

## Loan register

The Loans workspace uses option B, a full-width register that opens a separate loan page. Search by reference, name or Member ID and filter for overdue installments, setup or terms review, or no posted debt. Select Open loan in a row, double-click a row or press Enter. Back to loan register preserves the search and filter.

Select Record disbursed loan, then choose the member inside the form. Copy the society's approved reference, original principal, fixed annual rate, approval date and actual disbursement date. References preserve leading zeros and must be unique after trimming and ignoring case. Monthly and yearly repayment are available; interest posting defaults to monthly and is a separate field. Optionally supply both the first installment date and agreed amount. No amount or rate is assumed for the society.

Saved terms are immutable in this increment. Search by reference, Member ID or member name, then select View loan details. Both staff and administrators can record loans. The register shows original principal, not a current loan balance.

[Indian bank research](docs/research/indian-bank-loan-rules.md) documents daily reducing balances, monthly rests and differences between lenders. The owner approved the [monthly policy and worked example](docs/specs/loan-calculation-proposal.md). It uses daily closing principal, actual days over 365 or 366 by year, monthly rounding to paisa and no interest on unpaid interest.

Open the loan page. An administrator can enable the policy for monthly repayment with monthly posting, an agreed installment above initial monthly interest, and the first installment on the first of the month after disbursement. The policy assignment is preserved with the loan. Yearly or other first-due-date arrangements remain register-only.

Record payment accepts the receipt date, total amount and reference. It posts earlier completed months, then pays the oldest due installments, interest before principal. Remaining money reduces principal. Partial installments stay open. Extra principal keeps the agreed installment steady and reduces the remaining term, with a smaller final payment. The saved history shows the actual allocation after posting.

Enter receipts in date order. Post monthly interest closes the selected completed month and earlier months, and records the following month's installment. Enter all receipts for a month before closing it. Repeating posting is safe. Receipts dated before a later entry or within a closed month are rejected; correction and reversal workflows are not implemented.

The loan page shows posted principal, unpaid interest and overdue installments separately for the selected balance date. Its tabs show installments, posted history with receipt allocations, and recorded terms. At smaller window heights, scroll inside the card. The No posted debt status does not establish that all interest has been posted. It also shows the latest closed month. Unposted accrual is excluded, and overdue installments are part of the existing debt. Fees and yearly interest due-date rules remain unresolved.

## Run on Windows

Target Windows 10 and 11 on x86 and x64 computers. Windows 7 remains a compatibility goal, not a supported target: the current .NET 10 runtime cannot run there. Verify the exact Windows edition/build before rollout; a Windows 11 development run does not establish Windows 10 compatibility. See [validation](docs/validation.md) for tested environments.

For the regular installer, run `CooperativeLedger-1.0.2-Setup.exe`. It installs for the current Windows user, adds a Start menu shortcut and provides an uninstaller. It chooses x64 or x86 for the computer and includes the .NET runtime. It contains no ledger, sample records or preset accounts. Updates and uninstall leave the selected ledger folder intact. The direct-download installer is unsigned, so Windows can show an unknown-publisher warning.

For a portable build, extract the entire distribution ZIP and run `CooperativeLedger.Desktop.exe`. Keep the files together. The distribution includes the .NET runtime and needs no internet or separate database installation.

First run asks you to create a ledger in an empty local folder or open a folder containing `ledger.sqlite`. A new ledger then asks for the society name and administrator credentials. Under Accounts, create a separate staff account for daily use. Passwords require 8 to 256 characters without additional composition rules. Keep the administrator password available for staff password recovery. There is no email/password recovery service.

The application remembers your chosen folder. Records and safety copies stay there when the app is updated or uninstalled. If the folder moves or becomes unavailable, choose its new location; the app will not create an empty replacement. Sign out to use Choose another ledger. One application instance may use a data folder at a time. App accounts control access within the app; Windows file permissions control access to the database itself.

If a previous ledger exists at `%LOCALAPPDATA%\CooperativeLedger`, first launch also offers Copy previous ledger. Close the old app, choose an empty destination, and use the new copy afterwards. The original database and its backups stay in place. The two copies do not synchronize. Copy any older backups you want to keep separately.

For development with isolated synthetic data:

```powershell
dotnet run --project src/CooperativeLedger.Desktop -- --data-dir C:\Temp\CooperativeLedger-demo
```

Keep the active database on a local disk. Never put it on an SMB share or in a OneDrive/synchronized folder. Copies of completed backups may be stored elsewhere. Future clients will send operations to the main computer rather than open its database.

## Backup, recovery and export

Use Backup and export > Back up now, then choose a new filename on a USB drive or another destination. The app preserves existing files and shows the last successful backup. Copy backups off the computer regularly, preferably after each day's entries. Keep several dated copies. A backup sitting only beside the live database will not survive loss of that computer.

To restore, sign in as administrator and choose a backup. The app checks the database format, version and integrity before replacing live data. It keeps the previous database under `BeforeRestore` in the data folder. Successful restoration signs out all sessions. Use credentials from the restored backup afterwards.

On a replacement computer, create a temporary society/administrator, then restore the backup. The backup replaces those temporary records. If the current database is damaged and cannot open, startup offers backup recovery and retains the damaged file. This recovery path relies on access to the local Windows profile, consistent with the agreed simple local-security model.

Export all to Excel saves a readable, importable snapshot of every implemented business record type. Use SQLite backups to recover account credentials and settings. The workbook includes members, staff, change history, export information, fees, dues, loans and savings, with their posted transactions and allocations. Stable internal IDs connect records. All amounts use INR with two decimal places. Annual rates retain their recorded precision.

### Import from Excel

Sign in as an administrator and open Backup and export. Choose Import using export template for an app-exported .xlsx workbook. Review Records, Balances after import and Errors. Click Import records only after checking the totals. Cancelling the preview changes nothing.

Save export template creates the original full-record layout. Save simplified template creates five blank sheets for Members, Loans, Loan payments, Savings deposits and Savings withdrawals, plus a guide. Paste values into the simplified sheets from row 8 and keep headers in row 7. Keep Member ID and loan reference cells formatted as Text before pasting so leading zeros survive. Use yyyy-MM-dd dates or Excel date cells. Blank membership fields default to yearly/calendar membership starting on the joining date.

Choose Import using simplified template for the simple workbook. Enter missing loan approval dates and savings opening dates in the setup window. Choose a shared savings policy and first full contribution month for each listed account, or explicitly choose balance only. Confirm the actual order if deposits and withdrawals share a date. Existing assigned accounts retain their policy.

Select the completed month-end through which to post loan interest. The app processes receipts in date order, calculates interest and principal allocations with the approved monthly policy, then closes through that month. Include every receipt for those months before importing; backdated corrections to closed history are not supported. The default cutoff is the last completed month. Review Calculations and Balances after import before confirming.

The simplified import calculates savings balances and contribution allocations for assigned accounts. Savings interest remains uncredited pending approved rules. It does not create membership charges or receipts. Different EMI due-date arrangements and yearly loan calculations remain unsupported. Give separate payments with the same date and amount distinct references. Use the exported workbook when same-day savings transactions need a more detailed order than all deposits before withdrawals or the reverse.

Keep the exported IDs, linked rows, allocations and savings Entry order when importing financial history. Formulas, broken links, conflicting records and inconsistent totals block the entire import. Balance cells are checks against transactions; they cannot create opening balances. This version does not convert arbitrary spreadsheets.

Excel import adds records and skips exact matches. It retains current society details, staff accounts, passwords and local change history. A complete SQLite safety backup is saved in BeforeImport inside the data folder. The preview expires after 30 minutes and must be repeated if ledger records change before confirmation. Supported workbooks are .xlsx, up to 25 MB and 100,000 data rows.

Opening an older database upgrades it to schema 5 and first saves the old file under `BeforeUpgrade`. Restoring an older backup upgrades a temporary copy before replacing the live database. The original backup stays unchanged. Backup validation replays loan and savings entries against their recorded policies to reject inconsistent balances or allocations.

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

`publish.ps1` produces a self-contained Windows x64 ZIP. Use `-Runtime win-x86` for the 32-bit Windows build. `package-msix.ps1` creates an unsigned x64/x86 MSIX bundle for the reserved Microsoft Store product. See the [Store release checklist](docs/store/README.md) for identity, assets, test results and remaining submission gates. Building a package does not publish it.

`package-installer.ps1 -Iscc <path-to-ISCC.exe>` builds the regular x64/x86 Windows installer using Inno Setup 6. It also accepts `-DotNet`. Each build uses a fresh staging folder and rejects database files, workbooks, signing keys and development artifacts. Application and Store versions derive from the desktop project. The installer keeps a fixed application ID and installation folder for later updates.

To test the published executable and native dialogs through Windows UI Automation, run this on an unlocked interactive desktop. The driver creates synthetic data under `artifacts/windows-ui-*`, saves screenshots, and closes its own application process.

```powershell
dotnet run --project tests/CooperativeLedger.WindowsUi -c Release -- artifacts/portable/win-x64/CooperativeLedger.Desktop.exe
```

## Design and workflow

The [staff workflow UX review](docs/reviews/staff-ux/README.md) contains the independent council scores, task sequences and Windows evidence. The local isolated demo starts with `artifacts/staff-ux-demo/Start-demo.cmd`; its synthetic account details are in that folder's `CREDENTIALS.txt`. The launcher supplies a separate data directory.

[ADR 0002](docs/adr/0002-local-windows-desktop.md) supersedes the old cloud architecture. Domain types and application operations have no WPF dependency. Infrastructure owns SQLite and Excel reading and writing. The desktop handles interaction and calls application operations directly. There is no HTTP listener or Windows service.

The theme preserves the earlier ink `#183c34`, muted `#62736b`, paper `#f7f8f3`, line `#dce3d9` and Arial/Georgia typography. The login layout was provisional and has been replaced.

Use Linear for specs/tickets and GitHub for branches/PRs. Linear was unavailable during this increment, so the spec remains local and no tickets were created. No commits or pushes are implied by a local build.
