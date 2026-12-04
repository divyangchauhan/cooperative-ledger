# New staff operator baseline review

I reviewed main e10e39a from the perspective of an operator learning the ledger. The ordinary register, dues and loan paths are workable. I would not hand this baseline to an untrained operator yet. The receipt completion screens and final loan-entry dialogs need changes before that handoff.

This review is independent. I did not read other reviewers' reports or scores, change application code, or control the desktop.

## Evidence and limits

- Core means artifacts/windows-ui-20261204-190222/actions.txt and the matching numbered .txt accessibility snapshots and .png screenshots.
- Supplement means artifacts/windows-ui-20261204-190523/actions.txt and its matching numbered snapshots and screenshots.
- I inspected the supplied action sequences, snapshots and screenshots. The 68 core check passes and supplemental journey completion establish the recorded transitions. They do not establish natural human hesitation or prove all exception paths.
- The coordinator reports the baseline executable as self-contained win-x64 on Windows 11 Home Single Language, version 10.0.26300, 64-bit. Windows 10 and an x86 executable were not tested in this evidence. Desktop DLL SHA256 is B75C45AE7487F66C761BD70447D76373752CA581CC8178294AB827D7C9D8E9F7.
- Physical keyboard-only operation, screen readers, power loss, removable-drive removal and society hardware remain untested. Enter and combo keyboard interactions in the driver are narrower evidence.
- The supplied supplement does not contain invalid-date entry despite the brief naming it. Staff loan-policy enablement restrictions, same-form duplicate loan reference correction, a register-only interest-close attempt, repeated explicit interest posting and confirmation of retained member search after a tab round trip are also not established by these sequences. The cells score the observed portions only; these missing scenarios do not pass acceptance.
- A5 and I5 are N/A because their workflows do not present financial balances. All other cells have a rating based on an observed part of the workflow. No rating claims unobserved behavior passed.

## Wrong-financial-entry blockers

1. Loan payment lacks target identity at the point of save. Supplement 0081.png shows only the allocation explanation, receipt date, amount and reference. There is no member ID, name or loan reference in the dialog. The ledger behind it has context, but the operator should not have to dismiss the entry form to check the destination. Put the target above the fields. This is a wrong-loan risk; the recording does not show an actual wrong-loan posting.
2. Saving a receipt can leave the visible debt unchanged. Supplement 0041.png shows Paid 0 and Outstanding 100 after a saved INR 40 dues receipt because the balance date remains 31 January. Supplement 0089.png shows principal INR 1,000 after full settlement because the view remains on 1 January. A new operator can read this as a failed or incomplete payment and try another receipt. Show the saved amount, date and resulting balance immediately. If preserving the historical view is intentional, explicitly identify the excluded receipt and provide a direct dated-balance action. No duplicate receipt was recorded by these journeys.
3. Interest close lacks target identity and full irreversible consequence. Core 0160.png has a date and an instruction to enter receipts first, but no loan identity or statement that later entry of receipts through that month is unavailable. Core 0168 then rejects a March receipt. Show member and loan identity, last closed month and the exact selected close boundary before posting. Explain that the current increment cannot accept a later correction for that closed period. This requires clearer existing-action guidance, not a new reversal feature.

## Operator observations

The application gets several important things right. The member form preserves leading zeros and rejects a duplicate ID. Dues calculation is explicitly a preview, and posting the same charge again keeps the recorded charge. Missing fee policies show the required effective date before calculation. History separates unposted estimates from posted debt and retains earlier-year arrears in the year-filter summary. Loan balances separate principal, posted unpaid interest and overdue installments. Restore warns about replacement, validates the file and retains the old database.

I lost the thread after saving a member edit. Supplement 0058-0064 searches for Meera, edits the selected member and saves. The resulting screenshot has a blank search box and a New member form. Keep the query and edited row selected so opening details is the natural next action.

A new staff member who forgets a password cannot discover recovery from the sign-in screen. Core 0219 and supplement 0101 offer only local sign-in and an incorrect-credentials message. Accounts explains password resets, but that information is behind sign-in. Put the administrator-reset instruction on the sign-in screen.

The loan form's optional-term guidance needs correction. Core 0104 says to leave both installment fields empty for a register-only record, even though the recorded yearly example correctly retains those terms. Explain separately that the pair may store approved terms and that only eligible monthly terms support calculations.

The first empty dues and loans screens assume a member already exists. Supplement 0008 says select a member when there is none. Supplement 0010 shows zero loans and an empty member choice. Both need a direct instruction to create a member in Members.

Missing historical fee rows are financially honest, but they need a next step. Supplement 0055 opens on twelve Fee needed rows. Identify the administrator's dated fee-policy task and preserve the period the operator came to investigate. Do not turn these estimates into posted charges automatically.

Native backup and restore interactions are mostly clear. An existing filename rejection closes the dialog and makes the operator start again. Preserve the destination during correction. Corrupt-backup feedback should say that the current ledger is unchanged and offer another backup. Staff should see who can restore even though the restore action is unavailable to them.

## Scores

Each table row is a separate criterion decision. Full evidence, obstacles and improvements are in new-staff.json. A score below 9 identifies an observed obstacle; the proposed improvements do not add financial rules or excluded features.

| Workflow | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| A | 9 | 9 | 8 | 6 | N/A | 8 | 8 | 8 | 9 | 6 | 8 | 6 |
| B | 9 | 8 | 5 | 8 | 9 | 9 | 6 | 9 | 8 | 9 | 9 | 8 |
| C | 9 | 9 | 9 | 8 | 9 | 8 | 9 | 9 | 9 | 8 | 8 | 7 |
| D | 9 | 9 | 9 | 8 | 9 | 9 | 8 | 9 | 9 | 9 | 8 | 8 |
| E | 9 | 7 | 7 | 6 | 5 | 9 | 7 | 6 | 5 | 8 | 8 | 7 |
| F | 9 | 8 | 8 | 7 | 9 | 8 | 8 | 9 | 8 | 9 | 8 | 7 |
| G | 9 | 7 | 4 | 5 | 6 | 7 | 7 | 4 | 5 | 7 | 8 | 7 |
| H | 9 | 9 | 5 | 7 | 9 | 8 | 9 | 5 | 8 | 6 | 9 | 7 |
| I | 9 | 8 | 9 | 9 | N/A | 8 | 8 | 9 | 8 | 9 | 9 | 7 |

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

## Cell observations

### Workflow A

- 1. Discoverability, 9. core 0001-0006, 0187-0192: setup labels and Accounts lead directly to staff creation.
- 2. Natural task sequence, 9. core 0001-0006 then 0187-0192: society setup completes and status directs the administrator to Accounts.
- 3. Navigation and context, 8. core 0210-0214 and 0192.txt: staff selection shares a panel headed Create a staff account or reset the selected staff password. Obstacle: The reset fields do not repeat the selected username next to the action. Improvement: Show Reset password for operator above the password fields when a row is selected.
- 4. Information at the right time, 6. core 0219.txt and supplement 0101: sign-in says only local staff or administrator account; incorrect credentials give no recovery route. Obstacle: A locked-out new operator has no instruction to contact the administrator. Improvement: Explain administrator password resets on the sign-in screen.
- 5. Financial clarity, N/A. N/A: A covers society and account access; it shows no financial balances or amounts.
- 6. Forms and data entry, 8. core 0192.txt, 0213-0214, 0228.txt: account creation and reset reuse New staff username and New password fields. Obstacle: The New staff username label remains relevant to creation but not a selected-staff reset. Improvement: Give create and reset explicit modes, with the reset target visible.
- 7. Efficiency for repeated work, 8. core 0210-0214: resetting requires selecting a row and finding password fields in a combined create/reset panel. Obstacle: The two commands share fields and require the operator to infer which fields apply. Improvement: Separate the reset action from account creation while retaining the selected staff member.
- 8. Error prevention, 8. core 0210-0214: password reset succeeds for selected operator; the target appears only in the grid. Obstacle: A wrong selected staff row is hard to notice at the final action. Improvement: Include the selected username in the reset action or confirmation text.
- 9. Feedback and completion, 9. core 0192, 0214, 0219, 0229, 0265: creation, reset, incorrect credentials, password change and restored sign-in have explicit outcomes.
- 10. Recovery and user control, 6. core 0219 and supplement 0101: invalid sign-in leaves the operator at Welcome back without recovery guidance. Obstacle: The only recovery explanation is behind sign-in in Accounts. Improvement: Put the administrator-reset route beside sign-in; retain clear post-restore credential guidance.
- 11. Consistency and language, 8. core 0192.txt and 0226.txt: Staff and Administrator are clear, but staff see Keep the administrator password available. Obstacle: The text addresses an administrator even while a staff account is signed in. Improvement: Tell staff to ask the administrator for a reset; reserve password custody guidance for administrators.
- 12. First use and exceptions, 6. supplement 0001 and 0101; core 0219: first-run instructions exist, but failed sign-in has no next step. Obstacle: The common forgotten-password exception ends with an error only. Improvement: Add role-appropriate recovery guidance before sign-in.

### Workflow B

- 1. Discoverability, 9. core 0006, 0010-0011, 0173, 0185: New member, View details, double-click and Enter expose the main member tasks.
- 2. Natural task sequence, 8. supplement 0058-0064: search Meera, edit, save returns to a blank New member editor. Obstacle: After editing an existing member the screen switches to creation instead of keeping that member ready for the next task. Improvement: Keep the edited row selected and make its details the next obvious action.
- 3. Navigation and context, 5. supplement 0058-0064 and 0064.png: the Meera search is blank after saving and no selected row is visible. Obstacle: Saving loses the search and selection that located the member. Improvement: Preserve search text and reselect the saved member by internal identity.
- 4. Information at the right time, 8. core 0006.txt and supplement 0064.png: a plain search box is followed by Search; the register has Member ID and Full name. Obstacle: The empty search box does not say which fields it searches. Improvement: Label it Search by Member ID or name.
- 5. Financial clarity, 9. core 0174-0177 and supplement 0018: details distinguish assessed, paid, outstanding, overdue, unposted periods and uncalculated loans.
- 6. Forms and data entry, 9. core 0007-0015, 0021-0024: leading-zero ID is retained, duplicate ID is rejected, and a name edit saves.
- 7. Efficiency for repeated work, 6. supplement 0058-0064: saving an edit clears the query and selection; core 0185 proves Enter opens details. Obstacle: Repeated work needs another search or selection after each edit. Full keyboard operation was not tested. Improvement: Keep query and selected member after save; test a keyboard-only edit and return.
- 8. Error prevention, 9. core 0012-0017: duplicate 0012 is rejected and abandoning entered member fields requires confirmation.
- 9. Feedback and completion, 8. supplement 0064.png: Member saved appears but the blank New member form replaces edit context. Obstacle: The success message does not name the saved member and the cleared context weakens confirmation. Improvement: Name the saved member and retain its selected row.
- 10. Recovery and user control, 9. core 0015-0017: cancelling the rejected duplicate opens Unsaved member and requires Yes before discarding.
- 11. Consistency and language, 9. core 0006.txt, 0024 and 0185: Member ID, Full name, Joining date and View details use direct language.
- 12. First use and exceptions, 8. supplement 0018.txt: no posted history gives zero totals and 36 Fee needed periods plus Open membership dues. Obstacle: A new operator must infer that fee setup is the next task from repeated Fee needed rows. Improvement: Explain that an administrator must configure a dated fee policy, and point to Open membership dues.

### Workflow C

- 1. Discoverability, 9. core 0025-0028: missing fee notice points directly to Add fee policy and disables calculation and posting.
- 2. Natural task sequence, 9. core 0028-0037, 0066-0074: configure dated fee, choose period, calculate; membership dates open within dues.
- 3. Navigation and context, 9. core 0070.txt: membership dialog identifies 0012 and Asha S. Shah and states inclusive dates.
- 4. Information at the right time, 8. core 0033.txt and 0070.txt: fee dialog explains prorating, but membership dialog offers Billing basis without defining calendar versus anniversary. Obstacle: A new operator can choose the wrong billing basis before learning its effect from the later summary. Improvement: Explain calendar and anniversary periods beside the billing-basis choice.
- 5. Financial clarity, 9. core 0033.txt, 0037 and 0087: effective date, inclusive-day prorating and preserved historical assessments are explicit and demonstrated.
- 6. Forms and data entry, 8. core 0033.txt: Partial-period fee uses FullPeriod and Prorated. Obstacle: FullPeriod looks like a code value rather than an operator choice. Improvement: Display Full period and Prorated, with the existing rule explanation.
- 7. Efficiency for repeated work, 9. core 0028-0037 and 0066-0074: fee and membership dialogs return directly to the member and period for calculation.
- 8. Error prevention, 9. core 0026-0027 and supplement 0107: missing dated policy prevents calculation/posting and gives the exact required effective date.
- 9. Feedback and completion, 9. core 0034, 0071, 0086-0087: policy and membership saves update the preview while prior assessments remain visible.
- 10. Recovery and user control, 8. core 0070.txt: membership edits explain that posted charges stay unchanged; fee policy has Cancel. Obstacle: The form does not explain calendar versus anniversary consequences before saving the choice. Improvement: Add a short selected-basis explanation before Save membership.
- 11. Consistency and language, 8. core 0033.txt and 0070.txt: technical FullPeriod appears beside ordinary Monthly and Calendar labels. Obstacle: The partial-period option reads differently from the other choices. Improvement: Use spaced operator-facing choice labels consistently.
- 12. First use and exceptions, 7. supplement 0008: no members or policy yields Select a member and billing period; supplement 0107 gives good administrator guidance once a member exists. Obstacle: At first use there is no member to select and no direction to create one. Improvement: Show Add a member in Members before configuring membership dues.

### Workflow D

- 1. Discoverability, 9. core 0055-0064 and 0173-0182: Year and past dues and member details both lead to the selected dues period.
- 2. Natural task sequence, 9. core 0062-0064 and 0178-0182: selecting a period or loan opens its ledger with member context.
- 3. Navigation and context, 9. core 0057-0061, 0091, 0177-0179: year, as-of date, member heading and loan reference identify the records being read.
- 4. Information at the right time, 8. supplement 0055.png: All years opens with twelve historical Fee needed rows before newer posted periods. Obstacle: The operator has to scroll or filter to find the recently settled charge among unposted historical rows. Improvement: Keep all history available but make recent posted activity easy to reach or preserve the originating period selection.
- 5. Financial clarity, 9. core 0091.txt, 0177.txt and supplement 0055.png: earlier-year arrears, posted totals, estimates and register-only loan blanks are distinguished.
- 6. Forms and data entry, 9. core 0056-0061 and 0089-0091: As of and Period start year control date and year selection, with older balances reported separately.
- 7. Efficiency for repeated work, 8. core 0055-0064 and supplement 0055.png: period selection opens the dues screen, then Record payment is another action; long history starts oldest first. Obstacle: Finding the current task in long history adds avoidable scanning. Improvement: Select the originating period on open and offer a clear recent-first ordering.
- 8. Error prevention, 9. core 0059 and supplement 0055: unposted rows remain estimates and opening history does not post charges.
- 9. Feedback and completion, 9. core 0057-0059, 0091 and 0174-0177: totals and row status update for the selected view and separate unposted data.
- 10. Recovery and user control, 9. core 0065, 0092 and 0178-0180: closing child windows returns to the member context without posting records.
- 11. Consistency and language, 8. core 0177.txt and supplement 0055.png: member summary uses overdue, grid uses Outstanding, member details also uses Unpaid INR. Obstacle: The same remaining dues amount changes label between views. Improvement: Use Outstanding for the amount and Unpaid or Part paid only for period status.
- 12. First use and exceptions, 8. supplement 0018 and 0055: no-history and missing-policy records are identified but only Fee needed is shown per row. Obstacle: There is no explanation in history of who supplies the missing historical policy. Improvement: Add a short next-step instruction for Fee needed periods and direct staff to the administrator.

### Workflow E

- 1. Discoverability, 9. core 0036-0048: Calculate charge, Post charge and Record payment are separate named actions.
- 2. Natural task sequence, 7. supplement 0036-0043: save a February receipt from January balances, then manually advance the balance date and refresh. Obstacle: The natural save-and-check sequence leaves the new receipt outside the visible balance. Improvement: After save show balances through the receipt date, or show a direct dated-current-balance action with the saved amount.
- 3. Navigation and context, 7. supplement 0031-0035 and 0034.png: leaving and returning retains date and member, but requires selecting the charge again. Obstacle: The selected charge is lost across navigation. Improvement: Restore the selected assessment after refresh and tab return.
- 4. Information at the right time, 6. supplement 0041.png: success says Payment recorded while Paid remains 0 and Outstanding remains 100. Obstacle: The screen does not explain that the receipt is later than the displayed balance date. Improvement: State the receipt amount/date and move the displayed balance to include it, or provide an explicit warning and one-step update.
- 5. Financial clarity, 5. supplement 0041.png and 0042-0043: INR 40 is saved but the visible remaining amount remains INR 100 until a date change. Obstacle: The operator cannot confirm the new INR 60 balance from the completion screen. Improvement: Show the resulting balance as of the saved receipt date in the completion feedback.
- 6. Forms and data entry, 9. supplement 0045-0053: overpayment 60.01 retains date/reference; changing only amount to 60 settles the charge.
- 7. Efficiency for repeated work, 7. supplement 0036-0043: the operator must discover the stale date, enter a later one and refresh after payment. Obstacle: Each historical-date receipt adds manual correction of the display. Improvement: Refresh through the receipt date after saving and retain the charge selection.
- 8. Error prevention, 6. supplement 0041.png: saved 40 receipt leaves an apparently unpaid 100 charge; core 0039-0040 proves posting itself is duplicate-safe. Obstacle: Stale payment feedback can prompt an unnecessary repeat receipt. No actual duplicate was observed. Improvement: Make saved receipt identity and the resulting dated balance visible immediately.
- 9. Feedback and completion, 5. supplement 0040-0043 and 0041.png: generic success conflicts with unchanged displayed balances. Obstacle: Completion does not confirm amount, receipt date or new remaining balance. Improvement: Show a receipt-specific success message and balance that includes that receipt.
- 10. Recovery and user control, 8. core 0054 and supplement 0050-0053: Cancel exits and overpayment can be corrected in place. Obstacle: The payment form lacks an explanation of whether a saved receipt can be corrected later. Improvement: State the supported correction limitation before Save payment, without adding a reversal feature.
- 11. Consistency and language, 8. core 0048 and supplement 0041.png: screen says Payment recorded plus old global Member saved. Obstacle: A stale message for a different task remains alongside payment completion. Improvement: Clear or replace the global status when the active workflow changes.
- 12. First use and exceptions, 7. core 0053 and supplement 0050-0053: overpayment error retains work but only says remaining balance exceeded. Obstacle: The message does not state the maximum currently payable amount. Improvement: Show the current payable remainder in the validation message, distinct from a historical displayed balance.

### Workflow F

- 1. Discoverability, 9. core 0093-0095 and 0135-0137: Loans exposes Record disbursed loan and Open loan ledger.
- 2. Natural task sequence, 8. core 0134-0138: saving an eligible loan requires selection, ledger opening and separate administrator enablement. Obstacle: The next step is described only in a status line after saving. Improvement: Keep the saved loan selected and make the existing Open loan ledger action the clear next step.
- 3. Navigation and context, 8. core 0108-0114 and supplement 0094: register can search loan/member, but shared journeys do not show a preserved search after a new save. Obstacle: The search field label does not reveal that Member ID or name also works. Improvement: Label search by reference, Member ID or name, and preserve search and selected loan after save.
- 4. Information at the right time, 7. core 0104.txt: instruction says Otherwise leave both empty for a register-only record, although yearly approved installment terms are saved at 0105-0107. Obstacle: A new operator may omit valid yearly approved terms to follow the form guidance. Improvement: Say both optional fields may record approved terms; explain separately which combinations allow calculations.
- 5. Financial clarity, 9. core 0105-0107, 0115 and 0137: original principal and approved rate are explicit; no policy means no calculated current balance.
- 6. Forms and data entry, 8. core 0104.txt: optional first installment and amount are labelled, but guidance implies register-only means leaving both blank. Obstacle: The form instructions conflict with the supported yearly record. Improvement: Rewrite the paired-field instruction without implying register-only terms must be empty.
- 7. Efficiency for repeated work, 8. core 0134-0138: select saved loan, open ledger, enable monthly policy. Obstacle: The saved-record handoff needs another manual row selection. Improvement: Retain the saved loan selection and make its ledger directly available.
- 8. Error prevention, 9. core 0121-0124 and 0104.txt: duplicate reference is rejected in the form; member identity and immutable terms warning appear before save.
- 9. Feedback and completion, 8. core 0105-0107 and 0138: loan save and policy enable succeed, but the status directs every new loan toward monthly policy. Obstacle: Yearly loans need a tailored register-only completion message. Improvement: Report saved reference and whether this record is eligible for enabled calculations.
- 10. Recovery and user control, 9. core 0104.txt and 0122-0124: immutability is stated before save; Cancel after duplicate rejection leaves the register unchanged.
- 11. Consistency and language, 8. core 0104.txt: approved disbursement language is clear, but monthly/register-only guidance contradicts optional yearly term entry. Obstacle: Register-only reads as if agreed terms cannot be retained. Improvement: Use one consistent explanation of recorded terms versus enabled calculations.
- 12. First use and exceptions, 7. supplement 0010: an empty loan register shows 0 loan records and an empty Member for new loan choice. Obstacle: No instruction explains that a member must be created first. Improvement: Show Add a member in Members before recording a loan; retain the explicit policy eligibility explanation.

### Workflow G

- 1. Discoverability, 9. core 0136-0139: the ledger has a prominent Record loan payment action.
- 2. Natural task sequence, 7. supplement 0078-0091: receipt entry works, but the settlement remains invisible until the operator changes the viewed date. Obstacle: Saving does not complete the normal record-and-confirm sequence. Improvement: Show a dated result that includes the receipt immediately after save.
- 3. Navigation and context, 4. supplement 0081.png and core 0143.txt: payment dialog has allocation guidance and fields, with no member or loan heading. Obstacle: The final receipt form does not identify whose loan receives the money. Improvement: Repeat member ID, member name and loan reference above the receipt fields.
- 4. Information at the right time, 5. supplement 0081.png; core 0168.txt: date-order requirements appear in the parent or after rejection, not in the payment form. Obstacle: The operator cannot check the valid receipt range without recalling the covered ledger. Improvement: Show latest entry date, last closed month and the accepted receipt-date range in the form.
- 5. Financial clarity, 6. supplement 0089.png: settlement success allocates INR 1,000 to principal while the total still says principal INR 1,000. Obstacle: A new operator must reconcile successful settlement with the old positive balance. Improvement: Show the resulting balance as of receipt date and keep the historical date explicit if retained.
- 6. Forms and data entry, 7. supplement 0081, 0086-0089: invalid amount preserves fields, but receipt defaults to today while the viewed ledger is historical. Obstacle: An unnoticed default receipt date could close prior months and prevent earlier receipts. Improvement: Require deliberate receipt-date confirmation when working from a historical view, and show the date-order boundary.
- 7. Efficiency for repeated work, 7. core 0139-0157 and supplement 0089-0091: repeated receipts reuse the ledger, but settlement needs manual date refresh. Obstacle: Manual refresh through a later date adds avoidable work after each historical-view entry. Improvement: Update the result view through the saved receipt date.
- 8. Error prevention, 4. supplement 0081.png; core 0168: invalid closed-month receipt is rejected, but payment identity is absent from the final form. Obstacle: A valid amount/date can be entered against an unintended open loan without a visible identity check. Improvement: Keep member and loan identity visible at Save loan payment and state the date-order constraint.
- 9. Feedback and completion, 5. supplement 0089.png: allocation success is specific but the visible principal does not change until 0090-0091. Obstacle: Completion leaves a false impression that settlement did not reduce the balance. Improvement: Show zero remaining principal immediately for this receipt and label the date used.
- 10. Recovery and user control, 7. supplement 0086-0088 and core 0168-0169: amount correction retains work; closed-date rejection says corrections are unsupported. Obstacle: The irreversible date-order consequences are explained after an invalid attempt rather than before save. Improvement: Explain no backdated correction support and latest permissible sequence in the receipt form.
- 11. Consistency and language, 8. supplement 0081.png and 0089.png: receipt date shows 04-12-2026 but balance date uses 01/01/2026. Obstacle: Date input presentation differs across the same loan workflow. Improvement: Use one unambiguous date format and example across loan dialogs and ledger.
- 12. First use and exceptions, 7. supplement 0092 and core 0168: settlement reaches zero and backdated error explains the constraint. Obstacle: A settled loan has no explicit Settled status, and the payment action still appears active. Improvement: Identify the settled state and disable unnecessary payment entry with a short reason.

### Workflow H

- 1. Discoverability, 9. core 0158-0160: Post monthly interest is visible beside Record loan payment and opens a one-date form.
- 2. Natural task sequence, 9. core 0153-0163: receipt is entered before explicit March close, then April balances show posted interest and installment.
- 3. Navigation and context, 5. core 0160.png: Post loan interest dialog contains close-through date but no member or loan reference. Obstacle: The irreversible close command lacks the target identity in its own dialog. Improvement: Show member ID/name and loan reference above the closing date.
- 4. Information at the right time, 7. core 0160.txt: instruction says enter receipts first and closes earlier months, but does not state that correction is unavailable. Obstacle: The strongest consequence appears only in the ledger status after closing. Improvement: State before posting that receipts through this month cannot subsequently be entered in this increment.
- 5. Financial clarity, 9. core 0163 and 0152: principal, posted unpaid interest and overdue installments are separate, with unposted accrual excluded.
- 6. Forms and data entry, 8. core 0160.png: one field is labelled Close through month end but there is no displayed date example. Obstacle: A new operator has no example confirming the required month-end date shape. Improvement: Show the resolved close-through month and a plain date example before posting.
- 7. Efficiency for repeated work, 9. core 0158-0163: a single close-through date posts the selected and earlier months; the next installment appears.
- 8. Error prevention, 5. core 0160.png and 0168: the close dialog lacks loan identity and irreversible receipt-lock explanation; later March receipt is rejected. Obstacle: The operator can close the wrong open loan or lock unentered receipts without full context in the form. Improvement: Show target loan, last close, selected closing boundary and the receipt-lock consequence before Post interest.
- 9. Feedback and completion, 8. core 0160-0163: posting succeeds, then the driver manually moves balances to April to inspect the new result. Obstacle: A historical balance view can hide the newly posted result. Improvement: Include the posted-through date and a direct view of the new balances in success feedback.
- 10. Recovery and user control, 6. core 0160.txt and 0168.txt: Cancel exists before posting; a March receipt later fails because the month is closed. Obstacle: The pre-post text says closes but does not explain no correction workflow is available. Improvement: State the irreversible consequence before posting and retain a clear Cancel action.
- 11. Consistency and language, 9. core 0138.txt, 0160.txt and 0163: Post monthly interest, close through month end and latest closed month describe the same action.
- 12. First use and exceptions, 7. supplement 0092.png: zero principal and interest are visible but Record loan payment and Post monthly interest still appear available. Obstacle: The settled loan gives no explicit completion state or reason to stop posting. Improvement: Label the loan Settled and explain which further actions are unnecessary; retain register-only explanation for ineligible loans.

### Workflow I

- 1. Discoverability, 9. core 0193-0199 and 0248: Backup and export has plainly named backup, Excel export and restore actions.
- 2. Natural task sequence, 8. core 0200-0208: an existing filename is rejected after the save dialog closes; retry requires starting Back up now again. Obstacle: Correcting the chosen filename adds a repeated dialog-opening step. Improvement: Keep the selected folder and reopen or retain the save dialog for filename correction.
- 3. Navigation and context, 9. core 0196, 0202 and 0256: last-backup path/time and retained prior-database path identify the affected files.
- 4. Information at the right time, 9. core 0202.txt and 0249.txt: backup includes accounts/settings; Excel cannot restore; restore replacement and restored credentials are explained.
- 5. Financial clarity, N/A. N/A: I validates backup/export/recovery interaction rather than presentation of financial balances.
- 6. Forms and data entry, 8. core 0201-0205: native Save accepts an existing name, then app rejects it outside the dialog. Obstacle: The correction happens after the filename form has closed. Improvement: Offer a new filename in the same save flow and preserve the chosen folder.
- 7. Efficiency for repeated work, 8. core 0200-0208: repeat backup/export on an existing name requires another action to reopen a dialog. Obstacle: The failure gives a new-name instruction but no direct retry. Improvement: Provide a retry that retains the destination and suggests a distinct dated filename.
- 8. Error prevention, 9. core 0202, 0205, 0250, 0253: existing files are preserved, corrupt backup is rejected, and cancelled restore changes nothing.
- 9. Feedback and completion, 8. core 0196, 0199, 0202 and 0250.txt: success paths are explicit; corrupt restore reports unsupported or damaged format only. Obstacle: Corrupt-restore feedback does not explicitly say the current ledger is safe or what to try next. Improvement: Say the current ledger was unchanged and direct the operator to choose another complete backup.
- 10. Recovery and user control, 9. core 0249-0261 and 0272-0279: restore asks before replacement, retains the previous file, and startup recovery preserves damaged data.
- 11. Consistency and language, 9. core 0202.txt, 0249.txt and 0256.txt: complete backup, Excel export and restore use distinct consistent terms.
- 12. First use and exceptions, 7. core 0250.txt and supplement 0109: corrupt restore gives no next step, and staff restore is hidden with no explanation. Obstacle: Staff cannot discover who can restore, and a failed restore does not suggest another backup. Improvement: Show administrator-only restore guidance to staff and a choose-another-backup instruction after validation failure.

The owner has not supplied human operator feedback in this evidence. These are council judgments from recorded Windows operation.
