# New staff operator review, round 3

I can follow the captured routine work without someone explaining the next button. Member identity remains visible in financial forms, errors keep the entered work, and completion messages say what happened to the balance. Five criteria still have specific friction for a new operator. I found no observed wrong-financial-entry blocker in these captures.

This is an independent assessment of the frozen self-contained win-x64 build in `artifacts/ux-round-3/app`, identified by desktop DLL SHA256 `F6D3A8BE484224DCA1FD4DBCA571F71BF947A56FB474E675C4799559B9394E26`. The supplied host is Windows 11 Home Single Language 10.0.26300 x64. I inspected actual numbered PNG screenshots alongside action logs and selected UI text captures. I did not control the desktop, change application code, read another reviewer's report or read earlier scores.

The evidence sets are `artifacts/windows-ui-20261204-194026` for the core journeys and `artifacts/windows-ui-20261204-194446` for the completed supplement. Each contains `actions.txt` and numbered PNG/TXT captures. The accompanying logs are `artifacts/ux-round-3/ui.log` and `artifacts/ux-round-3/journeys.log`. The separate file-correction log was read as supporting context; the scores below cite the completed core native-dialog replay.

The core driver filled the create-account password fields immediately before opening the separate password-reset form. I excluded those two unnecessary entries from the task sequence and efficiency judgment. The app's reset form names the selected operator and requires only the new password and confirmation.

## Scores

The column numbers refer to the twelve criteria in the shared brief. The JSON has all 108 cells, with evidence for each. There are 106 numeric scores and two justified N/A cells. I have not calculated an overall average.

| Workflow | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| A | 9 | 9 | 9 | 9 | N/A | 9 | 9 | 9 | 9 | 9 | 9 | 9 |
| B | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 |
| C | 9 | 9 | 9 | 8 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 |
| D | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 |
| E | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 |
| F | 9 | 9 | 9 | 8 | 9 | 8 | 9 | 9 | 9 | 9 | 9 | 9 |
| G | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 |
| H | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 8 | 9 |
| I | 9 | 9 | 9 | 8 | N/A | 9 | 9 | 9 | 9 | 9 | 9 | 9 |

Account/password work does not show or collect monetary amounts, so A5 is N/A. Backup/export/restore does not present a financial balance for interpretation, so I5 is N/A. The completeness and recovery of restored records inform I8-I10; interpretation of their monetary values belongs to D, E, G and H.

## Changes I would make

- C4, score 8. The membership form shows Calendar and Anniversary without explaining their period boundaries. A new operator choosing Monthly plus Anniversary must infer what that means. Add a short explanation and a date example beside Billing basis. Core screenshot 0071 shows the complete form.
- F4, score 8. The invalid installment-date capture has two different dates on screen. The field says 31 February 2026 in red, while the fixed summary still says 01 Feb 2026. Save correctly fails. Mark the summary date invalid until the field parses successfully. Supplement screenshot 0170 is the evidence.
- F6, score 8. The loan form requires scrolling between principal and approval fields and the installment fields. The fixed member and review summary help, but correcting the underlying values still requires moving between sections. Reduce the vertical gaps or group related dates and frequencies into compact rows. Keep the fixed summary and buttons. Core screenshots 0105 and 0126 show both ends of the form.
- H11, score 8. Post monthly interest and Post interest also close receipt entry for the chosen and earlier months. The paragraphs explain that consequence, but the action names omit it. Use a consistent label such as Post interest and close month. Core screenshots 0143 and 0165 show the current labels and warning.
- I4, score 8. The restore confirmation shows a file path but no society or record-date information from inside the backup. For similarly named valid files, I would want that identity before replacing the current ledger. Show available validated backup identity and date information in the existing confirmation. Core screenshot 0268 shows the prompt.

## What the evidence resolves

The member register supports the advertised double-click and Enter actions. The supplement also demonstrates a keyboard search-result selection and Escape return without a pointer fallback. Search, selected member and member-detail balance date survive the tested returns. The loan search and selected row survive leaving Loans. These observations support context retention; they do not establish a complete keyboard-only accounting workflow.

The dues history separates posted balances from unposted estimates and missing fees. Filtering to 2025 still reports earlier unpaid periods and INR 410 outstanding in core screenshot 0092. The member overview keeps register-only loans out of calculated totals and shows their original principal separately in screenshot 0183.

The supplement's dues overpayment retains its entered date and reference, then settles after changing only 60.01 to 60. A typed impossible date remains in the form with a concrete error and cannot silently save under the prior date. Correcting only the date then saves the retained amount and reference. Screenshots 0051, 0054 and 0146 show these states.

Receipt completion also advances an earlier viewed balance date to include the saved payment. Supplement screenshot 0041 shows the dues balance dated 01 Feb 2026 with INR 60 remaining. Screenshot 0092 shows the zero-rate loan settlement and zero principal at the receipt date. This avoids a misleading unchanged balance after Save.

The closed-month rejection retains the loan receipt's amount and reference. Correcting only the date saves one receipt in supplement actions 0202-0210. Repeating an explicit month close leaves history unchanged in actions 0194-0201. The warnings explain that reopening, correction and reversal are unavailable. I assessed how clearly the current supported behavior communicates those limits, rather than assuming a reversal feature exists.

The native backup and export journeys preserve existing files and return to filename selection. Corrupt and cancelled restores leave the current records intact. The valid restore tells the operator to use credentials from the restored backup and retains the prior database. Startup recovery offers a backup while preserving the damaged file.

## Wrong-financial-entry blockers and evidence limits

No observed wrong-member, wrong-period, duplicate-charge or silent-invalid-date posting remains in the reviewed journeys. The stale installment summary is an unresolved review inconsistency, but the invalid form cannot save in the replay. The restore identity concern is a decision-information gap. The evidence did not demonstrate an incorrect valid backup being restored.

The driver follows a predetermined path. Its timestamps do not measure a new employee's hesitation, learning time or error rate. The supplied 84 application tests, 30 WPF checks and 69 core UI assertions support verification but do not establish usability by themselves.

These scores cover the captured synthetic cases only. Screen-reader output, physical-keyboard operation, society hardware, large registers, Windows 10, a 32-bit Windows installation, removable-drive failure and power-loss behavior were not tested here. Backup disk-full or access-denied failures were not exercised by these captures. The x86 replay was not complete when this assessment was submitted and is not evidence for these scores. Some startup recovery dialog captures were unavailable at core actions 0286-0287; the recovery prompt at 0285 and the subsequent completed actions support only the observed recovery sequence.

No human owner usability feedback was supplied. These are reviewer judgments based on the supplied Windows interactions.
