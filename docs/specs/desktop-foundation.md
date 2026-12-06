# Desktop foundation

Approved in conversation on 3 December 2026. Start in the fresh repository and leave the older checkout untouched. Linear integration was unavailable during implementation; this spec has not yet been published to Linear. Existing project: https://linear.app/divyangchauhan/project/cooperative-ledger-c1b8354e4c9f/overview . Reconcile DIV-5, DIV-6 and DIV-7 before creating duplicate decision tickets.

## First increment

- Set the society name and initial administrator username/password on first run. Permit a separate staff account for daily work. Hash passwords with a unique random salt. The administrator can create staff accounts and reset their passwords. Signed-in operators can change their own password.
- Add, edit and search members by text Member ID or full name. Required fields are Member ID, full name and joining date. Reject duplicate IDs and preserve leading zeros. Keep a separate immutable internal identity. Record who changed a member and what changed.
- Persist data outside the installation. Allow one desktop process per data directory. Keep operations and permission checks in the application library.
- Save a consistent SQLite backup to a user-selected destination, including removable storage. Show the last successful backup time and destination. Keep automatic local safety backups before restore. Local safety copies alone do not satisfy the off-computer backup requirement.
- Restore only valid, recognized backups as an administrator. Validate the candidate before replacing live data, preserve the previous database, and sign out after successful restore. Reject corrupt files, foreign databases and unsupported schema versions without changing live records. Recovery on a replacement computer uses a newly created temporary administrator, then the restored accounts.
- Export all currently implemented business records to an .xlsx workbook without Excel installed. Include society details, members, staff directory without credentials, and change history. Preserve Member IDs as text. Split worksheets before Excel's row limit. Future financial increments must add their full posted history to export and reconciliation tests. This increment does not create empty loan/dues sheets suggesting implemented features.
- Verify persistence, role restrictions, password resets, duplicate IDs, corrupt/foreign backup rejection, backup round trips and exported values. Run the WPF app on Windows and report the actual tested environment.

## Following increments and unresolved inputs

Membership billing is implemented in the [membership increment](membership-dues.md). On 6 December 2026, the owner clarified that membership fees are yearly and monthly collections belong to a separate savings account. The [savings specification](member-savings.md) supersedes the earlier understanding of monthly membership collections. New members default to yearly membership, and savings accounts track deposits, withdrawals and monthly contributions separately. Savings interest rules remain pending. Previously confirmed configurable due days, per-member calendar/anniversary billing and inclusive-day prorating remain the basis for yearly fees unless revised. Existing monthly dues records remain intact. Late fees and a third partial-period option still need confirmation.

Loans record approved disbursements with fixed approved annual rates, daily closing principal interest, monthly default interest posting independent of monthly/yearly repayments, and versioned calculation rules. Keep partial installments open, distinguish principal outstanding from overdue installments, and record late fees separately. Disable fortnightly repayment. Extra-payment allocations and term shortening require approved policy. No pre-save principal/interest preview is required.

The owner approved the [monthly loan policy and worked example](loan-calculation-proposal.md) on 4 December 2026. It resolves monthly day count, rounding, late/partial payments, unpaid interest and extra principal. Calculation tests use independent literal expected amounts. Yearly interest due dates, fees, reversals and custom first-due-date arrangements remain unresolved.

Excel migration is a controlled script, not an in-app upload. Obtain an anonymized workbook to confirm fields and stable source IDs. Import all available history with previews, exact-match skips, conflicts and repeat-run idempotency. Reconcile member dues and loan balances.

Statements use the same posted records as the ledger and imports. Membership statements are per member; loan statements per loan. Date ranges include prior transactions in opening balances. Show society/member identifiers, opening/closing balances and period-end overdue amounts. Include dues/payments/late fees/adjustments or loan terms/installments/interest/payment allocations as appropriate. Preview, A4 print and PDF must agree, including page breaks and repeated headings.
