# Bookkeeper assessment, round 3

I reviewed the frozen Windows build from the perspective of an experienced society bookkeeper. The supplied journeys support the normal member, dues, loan and backup tasks. I found four cells with identifiable friction. I did not find a demonstrated wrong-financial-entry blocker.

The review uses the approved membership and monthly loan specifications and the shared staff-workflow brief. I did not read other reviewers' reports, earlier scores or aggregates. I did not operate the desktop or change product code.

The evidence is the self-contained win-x64 application on Windows 11 Home Single Language 10.0.26300 x64. I verified the desktop DLL SHA256 as `F6D3A8BE484224DCA1FD4DBCA571F71BF947A56FB474E675C4799559B9394E26`. These scores do not cover an x86 run.

In the JSON, C refers to numbered actions, PNG screenshots and TXT snapshots under `artifacts/windows-ui-20261204-194026`. S refers to `artifacts/windows-ui-20261204-194446`. For example, S0170 means action 0170 and its corresponding screenshot and snapshot. I read both complete action logs and inspected actual screenshots of setup, errors, financial forms, period history, member summaries, account recovery, backup dialogs and restore. I used assertion results to corroborate those transitions, not as a replacement for inspecting them.

The 108 cells are in [bookkeeper.json](bookkeeper.json). There are 103 scores of 9, four scores of 8 and one justified N/A. A5 is N/A because credential setup and account administration do not enter or display financial amounts. I have not calculated an overall average.

| Workflow | Criteria 1 through 12 |
| --- | --- |
| A | 9, 9, 9, 9, N/A, 9, 9, 9, 9, 9, 9, 9 |
| B | 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9 |
| C | 9, 9, 9, 8, 9, 9, 9, 9, 9, 9, 9, 9 |
| D | 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9 |
| E | 9, 9, 9, 9, 9, 9, 9, 9, 9, 8, 9, 9 |
| F | 9, 9, 9, 8, 9, 9, 9, 9, 9, 9, 8, 9 |
| G | 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9 |
| H | 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9 |
| I | 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9 |

The four remaining obstacles are specific.

- C4, information at the right time. C0033 and C0081 show the two dated fee entries. When adding the later policy, I can review the new figures but cannot compare them with the saved policy's monthly/yearly fees, due day and partial-period treatment on that screen. Show the effective policy beside the new entry. This matters because policies are immutable and a change in treatment can affect the next assessment.
- E10, recovery and user control. C0037 explains preview and posting, but it does not plainly say that the new charge cannot be edited or reversed. C0047 gives that warning for the later receipt. Put the charge-specific warning beside Post charge and ask the operator to check member, period and amount before posting. This asks for clearer notice, not a new reversal operation.
- F4, information at the right time. S0170 shows an invalid typed first-installment date, 31 February 2026, while the review summary still presents the previous valid date, 01 Feb 2026. Save correctly fails. The summary should say Invalid date or omit that value until the field is valid, so the bookkeeper does not compare the agreement against a stale date.
- F11, consistency and language. C0105 shows the final review amount as 100000, while the saved register uses 1,00,000.00. S0240 splits Member ID and Repayment within words. Use grouped two-decimal INR amounts in the valid review summary and minimum column widths that keep words intact.

Several details help with real collection work. C0092 keeps INR410 of earlier unpaid dues visible beside a 2025 filter. C0183 separates an original loan amount from its calculated principal and leaves unsupported balances blank. C0154 explains that a partial INR500 receipt paid only interest. C0168 separates principal, posted unpaid interest and overdue installments and says overdue installments are already part of the debt.

The supplemental receipt journeys resolve a common source of confusion. S0041 advances the dues display from the earlier balance date to the receipt date and shows INR60 remaining. S0051 through S0054 corrects the amount without losing the entered reference and finishes with zero remaining. S0092 does the equivalent for a zero-rate loan settlement. S0146 through S0149 retains the impossible date for correction and then saves the intended receipt date. S0207 through S0210 retains amount and reference while the operator corrects a closed-month date.

I would use the displayed member and loan identity as the primary check before entering a receipt. Those identifiers are repeated in the receipt forms. The monthly close warning also tells the operator to enter all receipts first and explains that reopening is unavailable. I have not treated absent reversals or yearly calculations as a request to invent new rules.

No wrong-entry blocker was demonstrated. Duplicate member and loan identifiers, overpayments, impossible dates and closed-month receipts were rejected in the supplied sequences. The stale loan-date summary is an information defect, not evidence that the invalid date can save. This review cannot establish that every possible wrong entry is prevented.

The core driver's unnecessary create-account password entries before opening the separate reset dialog are excluded from my efficiency judgment. The reset screen itself asks for only the new password and confirmation.

The evidence reports 69 core UI checks and completed supplemental journeys. The reported 84 application tests and 30 WPF checks do not prove staff usability. Scripted keyboard sign-in, search, selection, Enter and Escape were exercised, but no physical-keyboard staff session or screen reader was tested. Driver timings do not measure hesitation.

Windows 10, a 32-bit Windows installation, society hardware, power loss, USB removal and disk-full backup failure were not tested. Startup recovery lost two transient captures, so its success also relies on the later restart and retained-file observations. The saved prior database path is visible in the successful restore dialog. No human owner usability feedback was supplied for this assessment. Linear remains unavailable according to the shared brief, so this report is local tracking.
