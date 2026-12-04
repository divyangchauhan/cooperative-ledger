# Interaction and accessibility review, round 3

I reviewed the frozen win-x64 desktop build using the core and supplemental Windows captures. The normal sequences preserve member identity and show clear completion messages. Rejected payments retain the entered values. I found six cells below 9, concentrated in date-error focus, a stale loan summary and inconsistent dues terminology. I found no demonstrated wrong-financial-entry blocker in these recordings.

## Evidence and independence

The desktop DLL SHA256 supplied for this review is `F6D3A8BE484224DCA1FD4DBCA571F71BF947A56FB474E675C4799559B9394E26`. The executable under review is self-contained win-x64. The host was Windows 11 Home Single Language, version 10.0.26300 x64. I did not run the desktop or change application code.

I read the shared brief and inspected actual PNG captures, their UI Automation text and action transitions under `artifacts/windows-ui-20261204-194026` and `artifacts/windows-ui-20261204-194446`. Their logs are `artifacts/ux-round-3/ui.log` and `artifacts/ux-round-3/journeys.log`. Number references in the JSON identify the matching action and numbered capture where one exists. I did not read earlier council reports, another reviewer's report or an aggregate.

The core password-reset driver filled the unrelated create-account password fields before opening the dedicated reset form. That is a driver artifact, so it does not count as a required product step.

The JSON contains 108 cells. It scores 106 applicable cells and marks financial clarity for accounts and backup as N/A because those screens present no calculated financial values. Six applicable cells score 8. The remaining applicable cells score 9. These are judgments about the recorded scenarios, not a claim that every accessibility behavior has been tested.

## Findings below 9

| Cells | Observation | Change needed |
| --- | --- | --- |
| D11 | Core 0062 labels remaining dues Outstanding. Supplemental 0228 labels the equivalent member-dues column Unpaid. Moving between the views requires mapping the terms. | Use Outstanding in both tables and retain Paid or Part paid as statuses. |
| E6, E7 | Supplemental 0146 retains the impossible Payment date and displays an inline explanation, but the screenshot and focus text place focus on Payment in INR. | Focus and select the invalid Payment date text after rejection. Retain the amount and reference. |
| F4 | Supplemental 0170 shows `31 February 2026` in First installment date while the fixed summary still says `01 Feb 2026`. Save is blocked, but the summary disagrees with the form. | Mark the summary date invalid or suppress the dated summary until the field is valid. |
| G6, G7 | Core 0173 and supplemental 0207 leave focus on Save loan payment after a closed-month date rejection. Supplemental 0210 proves the date can be corrected without re-entering the other fields. | Move focus to Receipt date when this rejection occurs. |

These findings do not justify changing the approved allocation or monthly interest rules. They concern how the existing form directs correction and presents the values being reviewed.

## What the evidence supports

The sign-in page explains staff-password recovery before authentication. The reset dialog names the selected account and explains sign-out. Supplemental 0117 keeps the new password fields after a wrong current password and focuses the field that needs correction.

The member register explains double-click and Enter. Supplemental 0123 through 0126 shows Down selecting the result, Enter opening details and Escape returning to the same selected row. Search, selected member and the chosen member balance date survive the later navigation replay. The visible blue row highlight and dotted focus outlines are distinguishable in the supplied captures.

Dues screens identify the member and period before payment. They separate posted amounts from estimates and missing-policy periods. Core 0092 keeps earlier unpaid balances visible under a year filter. Supplemental 0042 advances the visible balance date to include the new receipt, so a successful payment does not leave a stale remaining balance on screen.

Loan forms retain member identity outside the scrolling field area and keep Save and the terms summary visible. Monthly ledgers distinguish principal, posted unpaid interest and overdue installments. They explain that installments are part of the debt and that unposted interest is excluded. Register-only yearly loans explain their limits before disabled actions. The staff view gives an administrator as the next step for enabling an eligible monthly policy.

The interest-close form names the loan, current close date and irreversible consequences. It tells the operator to enter receipts before closing their month. Supplemental 0200 through 0201 shows that repeating a close does not add posted rows.

Backup and export use native file dialogs. Existing filenames trigger a clear instruction and allow correction. Restore defaults to No, identifies the chosen backup and explains replacement and restored credentials. The corrupt-backup path leaves records intact, and both successful restore and damaged-database recovery retain a previous file.

## Wrong-entry blockers and limits

No wrong-financial-entry blocker was demonstrated. In particular, supplemental 0144 through 0149 records zero persisted receipts for an impossible date, then saves the retained amount and reference on the corrected date. Supplemental 0170 blocks an invalid optional installment date. Duplicate member and loan references, excessive payments and closed-month loan receipts are rejected in the supplied evidence.

Corrections and reversals after saving are unavailable. Saved approved loan terms cannot be edited, and closed months cannot be reopened. The product states these limits before the relevant action. This review does not treat a warning as a replacement for a future correction workflow, and it does not claim that the full range of real-world recording mistakes is recoverable.

The 84 application checks, 30 WPF checks and 69 core UI assertions are supporting evidence only. Native key injection demonstrates specific keyboard paths in this replay. It does not establish physical keyboard usability, complete tab order, screen-reader announcements or comfortable operation by society staff. Password control names are redacted in the evidence, so I did not infer missing accessible names from those redactions.

Screen readers, high-contrast settings, other display scaling, Windows 10, a 32-bit Windows installation, physical society hardware, power loss and USB removal were not tested for this assessment. No x86 replay result is included in these scores. Predetermined action timings do not measure human hesitation. Linear was unavailable according to the shared brief, so this local report remains the tracking record.
