# Interaction and accessibility review, round 1

The payment-date validation fails acceptance. An impossible typed date silently becomes the previous date and produces a saved receipt. The other captured receipt paths preserve rejected amounts, identify the member and loan, and show the new balance immediately.

I reviewed the frozen Windows captures independently. I did not read baseline reports, other reviewers' scores or a council aggregate. I did not control the desktop or change application code.

## Evidence and scope

- Core evidence is `artifacts/windows-ui-20261204-191329/actions.txt` and its numbered PNG and text snapshots. The log is `artifacts/ux-round-1/ui.log`.
- Supplement means `artifacts/windows-ui-20261204-191617` in the score cells. I inspected that run through action 0122. It stopped before a complete keyboard member-opening journey.
- Final supplement means `artifacts/windows-ui-20261204-191936/actions.txt` and its numbered captures. Its log is `artifacts/ux-round-1/journeys-complete.log`. I inspected its completed actions and the new keyboard, discard and invalid-date captures.
- The frozen application is the self-contained win-x64 build under `artifacts/ux-round-1/app`, desktop DLL SHA-256 `FBBC7D95904896E5D378A68506C9A5E523DF8CF6A652FDDB82E11C38F7618DD8`.
- The recorded runtime is Windows 11 Home Single Language 10.0.26300 x64. No other Windows version or architecture was tested in this review.
- The supplied 68 core UI checks, 84 application checks and 29 WPF layout checks provide supporting evidence. They do not establish natural human workflow or assistive technology usability. Driver timings do not measure hesitation.

Scores apply only to the observed parts of each criterion. A score for an efficient pointer sequence does not score an untested keyboard sequence. Screen-reader behavior is entirely unscored.

## Wrong-financial-entry blocker

E, invalid payment date. Final supplement actions 0140-0141 enter INR 10 and reference `invalid-date-probe`. The driver then types impossible 31 February 2026 and leaves the date field at 0142. Both 0142 and 0143 show Payment date reset to 04/12/2026 and an empty FormError. Save closes the dialog. Action 0144 reports one persisted probe receipt, and its screenshot says "Payment recorded: INR 10.00 on 04 Dec 2026" for member 0100 and the March 2026 period.

This is a wrong-date receipt, not merely an unclear error message. The form also says corrections and reversals are unavailable. Preserve invalid date text, display a date-specific error and prevent saving until the operator provides a valid date. Keep the amount and reference intact. Check other date inputs for the same failure, but do not claim they fail without a separate reproduction.

## What works in the observed paths

The dues screen distinguishes preview from posting. History keeps earlier arrears visible when a year filter hides their rows. The member overview separates calculated loan balances from register-only loans. Payment forms name the member, loan or period before saving. Overpayment rejection retains the entered date and reference, and correcting only the amount succeeds.

The saved-receipt paths also resolve a common source of confusion. When the operator has viewed an earlier balance date, saving a later dues or loan receipt moves the balance date forward and shows the new balance immediately. The capture states the date beside the result.

## Scores

Each row contains criteria 1 through 12 in the brief's order. N/A means the criterion does not apply to this workflow. NT means the requested behavior lacks sufficient observation. There is no overall average.

| Workflow | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| A | 9 | 9 | 9 | 9 | N/A | 9 | 9 | 9 | 9 | 7 | 9 | 8 |
| B | 9 | 9 | 9 | 9 | N/A | 9 | NT | 9 | 9 | 9 | 9 | 9 |
| C | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | NT | 8 | 9 |
| D | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 8 | 9 |
| E | 9 | 9 | 9 | 9 | 9 | 2 | 9 | 2 | 7 | 3 | 9 | 3 |
| F | 9 | 9 | 8 | 8 | 9 | 8 | 8 | 8 | 9 | 9 | 8 | 9 |
| G | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 8 |
| H | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 8 |
| I | 9 | 9 | 9 | 9 | N/A | 9 | 8 | 9 | 8 | 9 | 9 | 8 |

There are 108 cells in `interaction.json`. Twenty observed cells are below 9. Three cells are N/A, and two are not tested. The observed date blocker independently fails acceptance.

## Obstacles and concrete changes

### A10, Recovery and user control, score 7

The pre-sign-in advice says to use a known-credential backup, but the screen has no restore action or steps for reaching recovery while signed out. Link to the approved recovery procedure from sign-in and state how a locked-out administrator starts it without bypassing authentication.

Evidence: Core 0222 and supplement 0105 advise using a known-credential backup but show only username, password and Sign in.

### A12, First use and exceptions, score 8

A staff password has an actionable administrator reset route, but lost-administrator guidance stops at 'use a backup' without a reachable next step. Add the exact supported recovery steps or a help entry beside sign-in, including the need for known backup credentials.

Evidence: Core 0222 and supplement 0105 expose recovery advice before sign-in, but no way to reach the advised backup restoration is visible.

### C11, Consistency and language, score 8

The partial-period explanation exposes FullPeriod as one word, unlike the rest of the plain-language form. Display 'Full period' in the option and its explanation.

Evidence: Core 0033 displays the implementation-style word FullPeriod in its explanation, despite otherwise plain labels.

### D11, Consistency and language, score 8

The member overview exposes monthly-principal-v1 as calculation-rule language in the staff-facing summary. Use a readable approved-policy name in the main summary and reserve the version identifier for optional technical detail.

Evidence: Core 0180 exposes Calculation rules: monthly-principal-v1 in the selected loan summary.

### E6, Forms and data entry, score 2

An impossible typed date silently reverts to 04 Dec 2026 on focus loss, and Save records that substituted date instead of keeping the invalid entry for correction. Preserve invalid date text, show a field-specific error and block Save until the operator supplies a valid date.

Evidence: Supplement 0051 preserves amount 60.01, payment date and reference; 0052-0054 changes only the amount to 60 and saves. Final supplement 0142-0144 types impossible 31 February 2026, leaves the field, then saves one persisted receipt on 04 Dec 2026 with no validation error.

### E8, Error prevention, score 2

The payment form accepts a receipt after an impossible date entry silently restores the prior date, creating a wrong-date financial record. Treat date parse failure as an invalid form state that survives focus changes and cannot reach the save operation.

Evidence: Core 0039-0040 repeats posting without duplication; supplement 0051 rejects overpayment before 0054 settles the exact remaining amount. Final supplement 0142-0144 types impossible 31 February 2026, leaves the field, then saves one persisted receipt on 04 Dec 2026 with no validation error.

### E9, Feedback and completion, score 7

Completion reports a successful payment on the substituted date without explaining that the entered date was invalid. Reject before writing and show the invalid date beside its field; successful completion should only follow an explicitly valid entered date.

Evidence: Supplement 0042 moves the balance date to the new receipt date and shows INR 60 remaining; 0054 states paid and offers another period/member. Final supplement 0142-0144 types impossible 31 February 2026, leaves the field, then saves one persisted receipt on 04 Dec 2026 with no validation error.

### E10, Recovery and user control, score 3

The silently substituted date creates a saved receipt that the form explicitly says cannot be corrected or reversed. Prevent this save before mutation and preserve all fields for date correction. Do not add or assume an unapproved reversal workflow.

Evidence: Core 0054-0055 confirms discard; supplement 0051-0054 preserves rejected entries for correction. The irreversible-save warning is visible at core 0053. Final supplement 0142-0144 types impossible 31 February 2026, leaves the field, then saves one persisted receipt on 04 Dec 2026 with no validation error.

### E12, First use and exceptions, score 3

The impossible-date exception receives no validation message and becomes a saved receipt on the previous date. Handle impossible dates as a recoverable validation error with a valid-date example and unchanged amount/reference fields.

Evidence: Core 0026-0027 blocks unconfigured posting with instructions; supplement 0054 distinguishes full payment from partial-payment feedback. Final supplement 0142-0144 types impossible 31 February 2026, leaves the field, then saves one persisted receipt on 04 Dec 2026 with no validation error.

### F3, Navigation and context, score 8

Scrolling to the lower loan fields removes the member identity and loan reference from view while Save remains available. Keep the selected member and loan reference in a fixed form header through scrolling.

Evidence: Core 0105 shows the scrolled lower half of the form at Save, with member identity and reference outside the visible area.

### F4, Information at the right time, score 8

The operator reaches Save with the principal, annual rate and immutable-terms warning outside the visible viewport. Keep a compact identity and approved-terms summary beside the fixed Save area so staff can check the record before saving.

Evidence: Core 0105 shows installment terms and Save while member, principal, annual rate and the immutable-terms warning are above the scroll viewport.

### F6, Forms and data entry, score 8

The long single-column loan form forces a separate scroll back to check earlier financial entries before Save. Reduce avoidable spacing or group related fields while preserving typography, and keep the record summary visible.

Evidence: Core 0123 keeps duplicate-reference fields after rejection; 0105 shows a long vertical form with the earlier identifying fields offscreen at Save.

### F7, Efficiency for repeated work, score 8

Verifying the chosen member and principal at the end of every loan entry requires returning to the top of the form. Keep identity and principal visible while staff enter the installment and notes fields.

Evidence: Core 0136-0138 auto-selects the new loan; supplement 0098 retains selection on return. The scrolled form at core 0105 requires a return to the top to verify identity before saving. Full keyboard traversal is not tested.

### F8, Error prevention, score 8

The irreversible save can be activated when the member, reference and original principal are no longer visible. Pin the member, reference and principal next to the save controls, with the existing no-edit warning.

Evidence: Core 0123 rejects a duplicate and 0139 gates policy activation; at core 0105 the irreversible Save button is visible after the chosen member and reference have scrolled away.

### F11, Consistency and language, score 8

The immutable-terms warning says 'in this increment', which describes development scope instead of the operator's constraint. Say 'Saved loan terms cannot be edited' and use a readable calculation-policy status.

Evidence: Core 0123 tells staff that saved terms cannot be edited 'in this increment'; 0116 calls eligibility 'Rules not configured'.

### G12, First use and exceptions, score 8

A fully paid zero-rate loan still tells staff to check for unposted interest before treating it as settled. For an established zero-rate loan with zero posted principal and interest, state that there is no remaining recorded debt and avoid implying interest may accrue.

Evidence: Supplement 0096 shows a zero-rate fully paid loan but still instructs the operator to check for unposted interest before treating it as settled.

### H12, First use and exceptions, score 8

The zero-rate settled case keeps the normal posting action and generic unposted-interest warning without explaining whether anything remains to close. Show specific no-debt guidance for this case and clarify the effect of a further close without changing the approved calculation rules.

Evidence: Supplement 0096 keeps Post monthly interest enabled on a fully paid zero-rate loan and gives generic unposted-interest guidance.

### I7, Efficiency for repeated work, score 8

An existing-name rejection returns staff to the main screen, so they must reopen the save dialog before entering a new filename. Reopen or retain the native save dialog at the same folder with the attempted name selected after a conflict.

Evidence: Core 0203-0208 closes each save dialog after the existing-name rejection, requiring the operator to reopen the dialog to enter a new name. Full keyboard dialog operation is not tested.

### I9, Feedback and completion, score 8

The corrupt-restore failure does not tell the operator whether the current records are intact. State 'The backup could not be restored. Your current ledger is unchanged' and offer to choose another backup.

Evidence: Core 0199 and 0202 report saved output; 0259 reports successful restore and a prior-copy path. At 0253 failure text does not confirm that current records survived.

### I12, First use and exceptions, score 8

The corrupt-restore error explains the problem but gives no next action. Add a specific choose-another-backup instruction and keep the failed file's path available for identification.

Evidence: Core 0253 says only that the database is damaged or unsupported; supplement 0113 explains the staff restore restriction and next administrator step.

## Untested scenarios and accessibility limits

- Complete keyboard member search, selection and opening. Final supplement 0123 records no selected row and shows focus on View details. The driver selects a row through automation at 0124 before Enter opens it at 0125. This proves Enter works for an already selected row. It does not prove independent keyboard selection or identify the cause of the failed attempt. B7 remains unscored.
- Cancellation and invalid-date recovery for edited fee-policy and membership-date forms. C10 remains unscored.
- Screen-reader announcements, reading order, field descriptions, error announcements and keyboard focus restoration with a screen reader. UI Automation snapshots expose names and states, but are not a screen-reader session. Some grid row names contain raw record representations, such as DuesBalance and LoanListItem at core 0053 and 0165. Their spoken effect needs a screen-reader check before judging accessibility.
- Physical keyboard operation, complete tab order in financial forms, full native-dialog keyboard operation, high-contrast settings, text scaling and low-resolution society hardware.
- Invalid date handling in loan receipts, loan disbursement terms, membership dates, policy dates and interest close. Only the dues-payment date has the reproduced failure described above.
- Same-form correction of a duplicate loan reference followed by a successful save. The duplicate rejection and retained fields are visible; the core driver cancels afterward.
- Staff attempt to enable the approved monthly loan policy, and an explicit interest-close attempt for a register-only yearly loan. The policy descriptions and yearly terms are visible, but these role and exception actions are not demonstrated in the reviewed captures.
- Repeated explicit interest-close UI action and cancellation of its edited date. The form describes repeat behavior and presents Cancel, but that does not establish the interaction.
- Recovery from permission-denied backup destinations, a full disk, power loss or USB removal. The observed file failures are existing-name rejection and corrupt restore.
- Recovering a forgotten administrator password from the intact-database sign-in screen. The guidance is visible; the supported entry route is not demonstrated.
- Windows 10, 32-bit Windows, an x86 executable and a human society operator's work session. No owner feedback is included in these scores.

## N/A decisions

A5 is N/A because setup and authentication do not display financial values. B5 is N/A for member registration and search; the financial overview is scored under D. I5 is N/A because file management does not calculate or present financial balances, and workbook financial contents were not evaluated here.

The evidence supports targeted fixes within the existing workflows. It does not justify changing the approved financial rules or adding allocation previews, reversals or new billing features.
