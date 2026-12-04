# Bookkeeper baseline review

I would not hand this baseline to staff for unsupervised receipt entry yet. The approved figures reconcile in the recorded journeys. The immediate problem is knowing whose account is being changed and whether the number on screen includes the receipt just saved.

I reviewed main e10e39a using the shared Windows evidence only. I did not inspect other reviewers' reports, change application code or control the desktop. The reviewed executable was the self-contained win-x64 build at artifacts/ux-baseline/app. The driver ran it on Windows 11 Home Single Language, version 10.0.26300, 64-bit. The parent verified desktop DLL SHA256 B75C45AE7487F66C761BD70447D76373752CA581CC8178294AB827D7C9D8E9F7.

## Evidence and scoring

C means artifacts/windows-ui-20261204-190222. S means artifacts/windows-ui-20261204-190523. A reference such as S0041 means the numbered screenshot and accessibility snapshot, with the preceding sequence in that directory's actions.txt. Both action logs and the completion logs were reviewed. I inspected screenshots for the payment completion states, receipt and close dialogs, policy and membership forms, loan recording, search after editing, missing historical fees and backup filename failure.

The JSON contains all 108 cells in criterion order from the brief. Each cell gives its observation and any obstacle and proposed improvement. Scores describe observed workflow quality. They do not turn untested paths into passes.

| Workflow | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| A | 9 | 9 | 8 | 6 | N/A | 8 | 9 | 9 | 9 | 7 | 9 | 6 |
| B | 9 | 9 | 6 | 9 | 9 | 9 | 7 | 9 | 8 | 9 | 9 | 8 |
| C | 9 | 9 | 9 | 8 | 9 | 8 | 9 | 9 | 9 | 8 | 8 | 7 |
| D | 9 | 9 | 9 | 9 | 9 | 9 | 8 | 9 | 9 | 9 | 8 | 8 |
| E | 9 | 9 | 6 | 7 | 5 | 9 | 7 | 7 | 5 | 8 | 8 | 7 |
| F | 9 | 8 | 8 | 7 | 9 | 8 | 8 | 8 | 8 | 8 | 7 | 7 |
| G | 9 | 9 | 4 | 6 | 5 | 8 | 7 | 4 | 5 | 7 | 8 | 7 |
| H | 9 | 9 | 5 | 7 | 9 | 8 | 9 | 6 | 8 | 6 | 9 | 7 |
| I | 9 | 9 | 9 | 9 | N/A | 9 | 8 | 9 | 9 | 9 | 9 | 7 |

A5 is not applicable because account setup does not show financial balances. I5 is not applicable to these backup/export screens. The exported workbook's financial readability was not reviewed.

## Wrong-entry blockers

1. The loan payment form has no loan or member identity. C0143 and S0081 show allocation guidance, date, amount and reference, then Save loan payment. They do not name the selected loan, Member ID or member. C0176 establishes that a member can have multiple loans. The operator needs identity at the point of saving. Repeat it in the dialog; this requires no allocation preview.

2. Historical views remain on screen after new receipts without an explanation. S0037-0041 records INR 40 on 1 February while the 31 January view still says paid INR 0 and outstanding INR 100. The completion says only that payment was recorded. S0082-0089 settles a zero-rate loan for INR 1,000 while the 1 January view still shows principal INR 1,000. Those numbers are valid historical balances, but the completion fails to tell staff that. Staff can quote the wrong remaining balance or attempt another receipt. Show the saved receipt's resulting balance with its date, or explicitly explain the retained historical view and offer an immediate current view.

3. The interest-close dialog does not identify the member or loan. C0160 names only the month end and warns that earlier months close too. C0168 demonstrates that a March receipt is rejected after March is closed. Keep loan identity and the exact affected range visible before Post interest, and state that a closed-month receipt cannot be entered or corrected in this increment.

No incorrect arithmetic or corrupted financial record was observed. These are interaction blockers because they permit or encourage choosing the wrong record, quoting a wrong balance, or closing the wrong account.

## Daily bookkeeping observations

The history screens do useful work. C0058 separates posted balances from five unposted estimates. C0091 retains INR 410 of earlier arrears when 2025 is selected. S0055 leaves historical fees blank and marks Fee needed rather than inventing zero charges. C0177 distinguishes a calculated loan balance from a register-only yearly loan. Keep these distinctions.

Dues receipt correction works well. S0046-0053 rejects INR 60.01 and accepts INR 60 after only that field changes. Date and reference survive. Charge posting is also safe to repeat in C0038-0040. These are valuable protections for daily work.

The member register loses the operator's place after a small edit. S0058-0064 searches Meera, selects the member and changes her name. The resulting screenshot shows an empty search and a New member editor. Preserve the search and selected member so the next action can be View details or Enter.

The yearly loan form has misleading guidance. C0104 says to leave both installment fields empty for a register-only record, even while the accepted yearly record contains an approved first installment and agreed amount. Recording agreed terms and eligibility for calculations are separate matters. Explain both without telling staff to omit approved terms.

The empty-ledger messages need concrete next steps. S0008 asks staff to select a member when none exist. S0010 shows zero loans without directing staff to create a member. S0101 offers no password-recovery guidance. C0250 identifies an invalid backup but does not say to choose another valid copy. S0109 hides restore from staff without explaining who can perform it.

## Limits and follow-up evidence

The supplied scripts demonstrate selected Windows UI actions, not natural staff hesitation or keyboard-only completion. No screen reader, physical society hardware, Windows 10, 32-bit Windows installation, x86 executable, power loss or USB-removal test was established by these runs.

The supplemental log contains no invalid-date entry, despite invalid dates being named in the brief. It corrects a dues overpayment in place and a loan total in place, but does not correct a closed-month date in the same form. The duplicate loan reference is rejected and then cancelled; correction and saving that duplicate-reference form were not demonstrated. Staff restriction on enabling the monthly loan policy was not exercised in these evidence sets. The settled loan is inspected, but no explicit close on that settled loan is attempted. A full departure-and-return search-preservation journey with multiple members is not present. These scenarios remain untested.

The recorded monthly sequence matches the approved example, including the late INR 5,000 receipt, partial INR 500, and INR 14,500 receipt containing INR 10,000 extra principal. The review does not ask for new financial rules, payment allocation previews, reversals or yearly calculations. It asks for clearer identity, date and completion information around the operations already implemented.

The council review is not owner feedback. No staff or owner usability session was supplied. Linear is unavailable, so the local brief and these files are the tracking record.
