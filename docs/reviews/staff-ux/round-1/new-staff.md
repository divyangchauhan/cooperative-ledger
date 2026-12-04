# New staff review, round 1

The dues payment date failure blocks acceptance. A first-time operator can type an impossible date, leave the field and save a receipt dated 4 December 2026 without any validation warning. The remaining findings concern missing next steps, scrolling at irreversible saves, and confusing exception messages.

I assessed the frozen build independently as a new staff operator. I did not read a baseline, another reviewer's report or an aggregate. I did not operate the desktop or change application code. These are judgments from recorded Windows interactions, not owner feedback or measured human task times.

## Evidence and environment

Core means `artifacts/windows-ui-20261204-191329`, including `actions.txt` and the cited numbered PNG/TXT captures. Supplemental without the word final means the completed portions of `artifacts/windows-ui-20261204-191617`. Final supplemental means `artifacts/windows-ui-20261204-191936`, which completes through action 0144. The first supplemental attempt stopped at the keyboard selection journey. I did not treat that attempt as a completed journey.

The core log is `artifacts/ux-round-1/ui.log`; the final supplemental log is `artifacts/ux-round-1/journeys-complete.log`. The driver reports 68 core checks. The coordinator reports 84 application tests and 29 WPF layout checks. Those counts do not establish usability. The supplemental log's final PASS also does not negate its recorded invalid-date receipt.

The executed build is the coordinator's self-contained win-x64 build under `artifacts/ux-round-1/app`. I independently checked `CooperativeLedger.Desktop.dll` SHA-256 as `FBBC7D95904896E5D378A68506C9A5E523DF8CF6A652FDDB82E11C38F7618DD8`. The recorded system is Windows 11 Home Single Language 10.0.26300 x64. This review establishes no Windows 10, 32-bit installation, screen-reader, physical society hardware, power-loss or USB-removal result.

## Scores

The companion JSON contains 108 cells with numeric criterion IDs 1 through 12. There are 103 scored cells, 27 below 9, three N/A cells and two not-tested cells. A score describes only its cited behavior. Omitted scenarios below remain untested even where another observed part of that workflow has a score.

| Workflow | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| A | 9 | 9 | 8 | 9 | N/A | 8 | 8 | 9 | 9 | 8 | 9 | 8 |
| B | 9 | 9 | 9 | 9 | N/A | 9 | NT | 9 | 9 | 9 | 9 | 9 |
| C | 9 | 9 | 9 | 8 | 9 | 9 | 9 | 9 | 9 | NT | 8 | 9 |
| D | 9 | 9 | 9 | 8 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 8 |
| E | 9 | 9 | 9 | 9 | 9 | 2 | 9 | 2 | 4 | 3 | 9 | 3 |
| F | 9 | 9 | 8 | 8 | 9 | 8 | 8 | 8 | 9 | 9 | 8 | 8 |
| G | 9 | 9 | 9 | 8 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 8 |
| H | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 8 |
| I | 9 | 9 | 9 | 9 | N/A | 9 | 8 | 9 | 8 | 9 | 9 | 8 |

1. Discoverability.
2. Natural task sequence.
3. Navigation and context.
4. Information at the right time.
5. Financial clarity.
6. Forms and data entry.
7. Efficiency for repeated work.
8. Error prevention.
9. Feedback and completion.
10. Recovery and user control.
11. Consistency and language.
12. First use and exceptions.

N/A applies to financial clarity for accounts, member identity entry and backup operations. These screens do not enter or calculate financial amounts. NT applies to C10 cancellation of changed fee/membership dialogs and B7 a complete practical keyboard route.

## Wrong-financial-entry blocker

E, final supplemental 0140-0144. The driver enters INR 10 and reference `invalid-date-probe`, types 31 February 2026 and leaves the date field. Capture 0142 shows 04/12/2026 and an empty FormError. Action 0143 saves. Action 0144 records a closed form and one persisted probe receipt. Its screenshot reports Payment recorded: INR 10.00 on 04 Dec 2026 for the March 2026 period.

The impossible date silently falls back to the existing date. The operator cannot correct the rejected text because it disappears, and the application explicitly says receipt corrections and reversals are unavailable. Keep invalid typed date text visible, mark the date field and block Save until the operator corrects it. Verify that blurring the field and then saving creates no receipt.

This is a demonstrated wrong-date entry. The evidence does not establish that other date controls share the defect. Test them before claiming they are safe.

## What works for new staff

The main tabs name the tasks plainly. Member details provide direct routes into the correct dues or loan record. Leading zeros survive member and loan entry. Missing fees disable calculation and posting and tell staff which effective date and administrator action are required.

Dues history separates posted values from estimates and retains an earlier-arrears notice when a year is selected. Payment dialogs identify the member and loan or period. Overpayment correction retains valid entries. Saving a receipt after viewing an earlier balance date updates the displayed date and amounts.

Monthly close explains its effect on earlier months and warns about receipt order before posting. Backup and restore explain the difference between a complete backup and Excel export. Restore names its source file, defaults to No, keeps the prior database and requires restored credentials afterward.

## Findings below 9

### A3, Navigation and context, 8/10

Core 0216.png: Accounts retains the prior red export-filename error while operator is selected.

The unrelated export error remains visible while resetting a password, so a new operator cannot tell which task it concerns. Clear task-specific status when changing tabs, or show it only on its originating tab.

### A6, Forms and data entry, 8/10

Core 0195.png and 0216.png: one form combines new username, password creation and resetting a selected staff account.

During reset, an empty New staff username field remains above the password fields. It is unclear whether it must be completed. Give the selected account a named Reset password action that opens a password-only form.

### A7, Efficiency for repeated work, 8/10

Core 0216.png: after filling password fields, reset controls sit below the visible viewport.

The operator must scroll from the selected account and password fields to the reset action. Keep account actions stationary and reduce the unused height of the account list.

### A10, Recovery and user control, 8/10

Core 0222.png and supplemental 0105: lost-admin guidance says to use a backup with known credentials, but the sign-in screen only offers Sign in.

A locked-out administrator gets no usable steps for reaching the suggested backup recovery. Add precise recovery instructions reachable before sign-in, including how to start the existing supported restore procedure and what records it replaces.

### A12, First use and exceptions, 8/10

Core 0222.png: staff recovery names Accounts; administrator recovery names a backup without a route to use it.

Lost-admin guidance stops before an actionable next step. Provide pre-sign-in instructions for the supported recovery route; do not imply an account bypass.

### C4, Information at the right time, 8/10

Core 0071.png: Billing basis offers Anniversary without explaining which date anchors it.

A new operator must infer whether Anniversary uses joining date or membership start. Explain beside Billing basis that Anniversary uses membership start, with a date example from the entered membership.

### C11, Consistency and language, 8/10

Core 0033.png: guidance exposes the option name FullPeriod as one joined word.

FullPeriod reads like an internal program value beside ordinary staff language. Display Full period fee and Charge for active days, keeping the existing calculation unchanged.

### D4, Information at the right time, 8/10

Core 0176.png: one row says Review dates after monthly membership is changed to yearly.

Review dates does not identify the overlapping posted period or what staff should review. Explain the conflict on selecting the row, naming both periods and the safe next action to review membership terms.

### D12, First use and exceptions, 8/10

Core 0176.png and supplemental 0056: Fee needed is understandable, but Review dates has no explanation or next step.

The operator cannot resolve a conflicting billing period from the displayed status alone. Add selected-row guidance naming the conflicting period and directing staff to review Membership dates.

### E6, Forms and data entry, 2/10

Final supplemental 0140-0144: after impossible date 31 February 2026 is typed and focus leaves, 0142.png/txt shows 04/12/2026 with no error; Save records INR 10 on 04 Dec 2026.

Invalid date entry silently falls back to the previous date and can create a receipt on a date the operator did not enter. Retain invalid date text, mark the field, and prevent Save until the operator supplies a valid date. Test blur and Save after an impossible date.

### E8, Error prevention, 2/10

Final supplemental actions 0142-0144 and 0144.png show an invalid date probe creates one persisted receipt on 04 Dec 2026.

Date validation fails to prevent a wrong-date financial entry; a warning to check fields does not stop silent fallback. Validate the typed date before posting and reject the transaction without changing fields or records until it is corrected.

### E9, Feedback and completion, 4/10

Final supplemental 0142 has an empty FormError; 0144 reports Payment recorded on 04 Dec 2026 after the impossible-date entry.

Success feedback arrives after silent date substitution and irreversible receipt creation, with no prior explanation of rejected input. Show a date-specific error in the open form before saving; preserve amount/reference and only show completion after a valid explicit date.

### E10, Recovery and user control, 3/10

Core 0053 warns that reversals are unavailable. Final supplemental 0142-0144 silently replaces invalid typed date, closes the form and persists the receipt.

The operator loses the chance to correct the invalid date before an entry that has no correction/reversal flow. Keep the invalid draft open and block Save until corrected; preserve the typed text and all other entries.

### E12, First use and exceptions, 3/10

Missing-fee/empty-charge guidance is clear in core 0026/0037. Final supplemental 0142-0144 provides no invalid-date exception and saves the wrong-date receipt.

An ordinary typing mistake bypasses actionable validation and becomes a financial record. Explain that February has no 31st day, retain the input, focus the date field, and require a valid date before Save.

### F3, Navigation and context, 8/10

Core 0105.png: the form is scrolled to its bottom with Save loan visible, while member, reference, principal and rate are above the viewport.

A new operator cannot check the target member and principal beside the irreversible Save action. Keep member and loan reference visible outside the scroller and provide a compact read-only summary of entered terms before Save.

### F4, Information at the right time, 8/10

Core 0105.png and 0123.png: instructions and immutable-term warning are at the top of a long scrolling form.

The warning and identifying details disappear while completing the last fields and saving. Keep member identity and the saved-terms warning fixed, and group the input fields more compactly.

### F6, Forms and data entry, 8/10

Core 0105.png: entering lower installment fields hides upper amount and identity fields.

Checking all approved terms requires scrolling back and forth before committing immutable data. Use a wider grouped form or a compact review summary while preserving stationary Save and Cancel.

### F7, Efficiency for repeated work, 8/10

Core 0095-0105 and 0128-0136: each disbursement requires a long vertically scrolling form even on the recorded desktop.

Repeated entries require scrolling between agreement fields and identity checks. Fit related date/frequency fields into compact rows and keep the member visible.

### F8, Error prevention, 8/10

Core 0105.png and 0123.png: duplicates are blocked, but normal save can occur with member/reference/principal out of view.

The final save context does not expose the values a staff member must verify for an immutable loan. Show the entered member, reference and principal in a fixed summary immediately above Save.

### F11, Consistency and language, 8/10

Core 0123.png: saved-term guidance says cannot be edited in this increment.

This increment is implementation language and does not explain a staff-facing limitation plainly. Say Saved loan terms cannot be edited. Check them against the approved agreement before saving.

### F12, First use and exceptions, 8/10

Core 0116.png: the yearly loan says Rules not configured and tells staff to open the ledger for balances.

For an unsupported yearly loan, Rules not configured suggests a missing setup task rather than an unavailable calculation. Say Yearly terms are recorded only. Balances and payments are unavailable for this repayment frequency.

### G4, Information at the right time, 8/10

Supplemental 0089.png: the INR 1001 rejection on a zero-rate INR 1000 loan says unposted interest must be posted before final settlement.

The generic interest instruction sends staff toward a needless month-close task when the entered amount is simply too high. For the zero-rate case, explain that the entered payment exceeds remaining principal; reserve interest guidance for a case where it applies.

### G12, First use and exceptions, 8/10

Supplemental 0089: an excess receipt on a zero-rate loan produces advice to post interest.

The exception advice does not fit the record the operator is working on. Use a zero-rate-specific overpayment explanation and preserve the existing fields for correction.

### H12, First use and exceptions, 8/10

Supplemental 0096.png: a zero-rate fully paid loan still says Check for unposted interest before treating the loan as settled.

The settled example leaves staff with a check that has no visible completion step even though its approved rate is zero. Make the zero-rate no-debt message specific, stating the zero rate and no posted principal/interest, without adding new financial calculations.

### I7, Efficiency for repeated work, 8/10

Core 0203-0209: selecting an existing backup/export filename closes the picker and returns a page error.

Correcting a filename requires launching the file picker again. Keep the native picker open when the destination exists, with the filename available for correction.

### I9, Feedback and completion, 8/10

Core 0253.png: corrupt restore reports only damaged or unsupported format.

The failure message does not state that the current ledger remains intact or say how to continue. Say Restore failed. Your current ledger is unchanged. Choose another complete backup.

### I12, First use and exceptions, 8/10

Core 0253.png: the corrupt-file failure lacks a next step despite successful startup recovery guidance in 0275.

A new operator may not know whether to retry, replace the live file or choose another backup. Tell the operator the live ledger is unchanged and to choose another complete backup; keep the existing recovery behavior.

## Untested scenarios and limits

- A full lost-administrator-password recovery journey is not demonstrated. The pre-sign-in text is visible and scored, but the described recovery route is not established.
- B's full keyboard search-to-selection-to-details journey is not established. Final supplemental 0123.txt shows focus on View details, not the grid. Down leaves no row selected; action 0124 uses automation selection. Enter then opens details and Escape returns. I cannot attribute that driver focus sequence to a general inability of the grid to support keyboard operation.
- Cancelling changed fee-policy and membership-date dialogs is not recorded. C10 is unscored.
- Staff loan-policy restriction, a rejected attempt to enable an ineligible yearly loan, and correcting a duplicate loan reference to a valid one in the same form are not recorded. The core run rejects the duplicate and cancels.
- Invalid loan receipt dates, invalid disbursement dates, invalid membership dates and invalid interest-close dates are not tested. The observed dues date failure must not be generalized into a passing or failing result for them.
- The final supplemental loan error is an excess amount corrected in the same form. The core closed-month error is cancelled; a valid correction of its date in that same form is not recorded.
- Repeating explicit month close, posting on a settled loan, and posting or paying a register-only yearly loan are not recorded. Visible guidance is assessable; those action outcomes remain untested.
- Backup write-denied/full-disk failure, USB removal, interrupted writes, using the saved previous-database copy to undo a restore, and recovery without an available valid backup are not established.
- All records are synthetic. I did not observe human owner feedback, actual society staff hesitation, sustained large-register work or complete keyboard-only financial entry.
