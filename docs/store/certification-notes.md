# Certification notes

Cooperative Ledger is a Windows WPF desktop application for local society recordkeeping. It does not provide banking services, approve loans, move money or connect to financial institutions. It records transactions already conducted by the society. No external account, subscription or network connection is needed to use it.

## First run

1. Launch Cooperative Ledger. Choose Create a ledger, then browse to an empty folder on a local fixed drive outside AppData and synchronized folders. Click Continue. Enter a sample society name and a local administrator username.
2. Choose a password of at least eight characters and enter it twice. These are local credentials created by the tester; no preset production credentials exist.
3. Create synthetic members in Members. Use Accounts to create a staff account if testing permissions.
4. For dues, add a fee policy as administrator through Billing information, with an effective date covering the desired period. Calculate and post a charge, then record a partial payment.
5. For savings, open an account, add a society savings policy, assign it and record a deposit or withdrawal. The interface explicitly states that savings interest is not calculated or credited.
6. For monthly loan calculations, record an already disbursed loan with monthly repayment and posting, a first installment on the first day of the following month and an installment above initial monthly interest. Enable the policy as administrator. Yearly loans remain register-only.
7. Use Backup and export to save a backup and an Excel workbook to new filenames. Restoring a backup requires an administrator and signs out the current session.
8. About and privacy is available on the first-run, sign-in and signed-in screens without internet access.

## Excel import in 1.0.2

Sign in as administrator and open Backup and export. Save export template and Save simplified template produce blank workbooks. Import using export template accepts app exports. Import using simplified template accepts member details, monthly loans, EMI payments and savings transactions, then asks for missing setup dates and shared savings policies. Calculate and preview shows the financial results before confirmation. Cancel changes nothing. Confirmation creates a complete safety backup before adding records. Repeating the same workbook skips identical records; conflicts block the import.

The package contains no sample ledger or preset accounts. Savings interest remains uncredited, and membership charges remain a separate reviewed operation.

## Restricted capabilities

runFullTrust is required for the WPF desktop executable, SQLite database access and native file dialogs. The process runs with the signed-in Windows user's ordinary permissions; it does not request elevation.

Version 1.0.1.0 removes unvirtualizedResources and the file-system virtualization exceptions after the 1.0.0.0 submission failed policy 10.6.3. AppData now holds only the remembered location. Ledger records live in a user-selected local folder outside AppData and remain after uninstall. No broadFileSystemAccess capability is declared.

To test retention, create synthetic records, close and uninstall the app, then reinstall and choose Open an existing ledger at the same folder. Sign in with the original local credentials. To test migration from a previous portable installation, close the old app and choose Copy previous ledger. This copies its database without deleting or replacing the original. It does not merge records or synchronize copies.

Public support: https://github.com/divyangchauhan/cooperative-ledger/issues

Developer website: https://github.com/divyangchauhan/cooperative-ledger
