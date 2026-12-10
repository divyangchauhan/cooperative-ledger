# Excel import

Requested on 10 December 2026. The owner confirmed: support the app's export format first. The uncle's workbook and whether it contains transactions or only balances are unknown. This supersedes the earlier script-only import boundary in desktop-foundation.md. Linear is unavailable; this spec is local.

## Contract

- Administrators can save a blank template, choose an .xlsx workbook, review validation and per-member reconciliation, and explicitly import it. Preview and cancel never write ledger data.
- Reuse exported business sheets and columns. Preserve Member IDs as text. A members-only workbook needs Member ID, Full name and Joining date; blank internal IDs receive deterministic identities, with yearly/calendar membership defaults. Other sheets use the exported identifiers and full records. No invented opening deposits, loan receipts, interest or balances.
- Import members, dated fees, dues assessments and receipts, loans and their posted entries/allocations, and savings policies, accounts, enrollments, transactions and allocations. Keep the target society, staff credentials and local change history. Staff and Change history sheets are reference-only; add an audit record for the import itself.
- Add records, skip identical records, and reject conflicts without overwriting existing records. Reject duplicate identifiers, broken references, inconsistent allocations/balances, formulas, invalid dates/amounts and unsupported formats. Repeated import is idempotent.
- New exports preserve savings entry order explicitly. Older exports reconstruct a valid history from their allocations and row order, or fail validation. Never guess financial amounts. Display imported totals before committing.
- Bind a preview to its signed-in session and exact ledger state. Retain the parsed workbook in memory so edits to the file cannot change what gets imported. Reject expired previews or a changed target ledger. Commit all business records in one SQLite transaction and retain a complete safety backup under BeforeImport.
- Keep workbook parsing and validation out of WPF. Reuse approved domain validation and loan/savings history replay. Do not change financial calculation policies.

## Verification

Use only synthetic data. Assert export/import/export fidelity, prior exports, split sheets, 100 members, leading zeros, typed dates and amounts, repeat import, conflicts, missing links, tampered allocations, overpayments/overdrafts, formula cells, role restrictions, stale/cancelled previews and transactional failure. Use independent expected figures from the approved savings and monthly-loan examples. Run solution tests, Windows build and the actual import dialogs. Record the Windows version tested.

## Approved simplified template

The owner reviewed the separate simplified workbook and requested implementation on 10 December 2026. Backup and export provides two named routes, Import using export template and Import using simplified template, plus a save-template action for each. The exported workbook keeps its posted records. The simplified workbook contains only member details, agreed monthly loan terms and actual dated money movements.

- Keep the approved five data sheets, with headers in row 7 and records from row 8. Members has seven columns, Loans nine, and Loan payments, Savings deposits and Savings withdrawals four each. Guide is informational. Both the reviewed draft and the app-generated version use the same data layout.
- Match members by normalized Member ID and loans by normalized loan reference, never by name. Reuse existing internal identities only when their details agree. Conflicting terms block the import. New members retain the Yearly/Calendar defaults from the reviewed template.
- Before preview, ask for missing loan approval dates, new savings account opening dates, and an explicit shared savings policy plus first full contribution month or balance-only choice. Existing account dates and assigned policies remain fixed. Existing deposits before enrollment stay unallocated.
- Sort transactions by effective date. Preserve worksheet row order within one transaction type on the same date. Ask for the order when a member has both savings deposits and withdrawals on one date. If the types interleave more than once on that date, use the full export format with its exact journal order.
- Calculate monthly loan history with monthly-principal-v1. Process all receipts before closing through the chosen completed month-end. Default to the last completed month. Show the cutoff and closing consequences before confirmation. First EMI dates must match the approved first-of-next-month policy. Reject unsupported terms, future entries, excess payments, overdrafts and receipts that would alter closed history. Loans older than 100 years require a separate migration review.
- Generate stable interest and installment identifiers. Give receipts stable identities from the loan/account and reference. Without a reference, use date and amount. Reject indistinguishable duplicates within the workbook and matching manually recorded receipts with another identity. Separate same-day, same-amount receipts require distinct references. Do not treat changed references as corrections. Exact repeated imports skip records; advancing the closing month can add new interest and installments.
- Use SavingsBook for balances and oldest-unpaid-first contribution allocations. Withdrawals reduce savings without reopening contributions. A balance-only choice has no contribution allocations. Savings interest is not credited because its rules remain unapproved. No membership charges or membership receipts are inferred from savings or EMI payments.
- Bind setup to the signed-in administrator and ledger fingerprint for 30 minutes. Retain parsed source data through setup and preview. No writes occur until explicit confirmation; the existing atomic transaction, safety backup and audit behavior applies to both formats.

Independent calculation tests use the approved loan and savings examples. They cover INR 1,019.18 January interest, INR 895.68 February interest, INR 96,019.18 principal and INR 395.68 unpaid interest after the partial receipt, and INR 81,914.86 principal plus INR 899.78 March interest after extra principal. Savings must finish at INR 450, with January and February fulfilled and March prepaid.
