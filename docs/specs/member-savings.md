# Yearly membership and monthly savings

Owner clarification and contribution example approved on 6 December 2026. Accounts, deposits, withdrawals, schemes and contribution allocation are implemented on `feature/member-savings`. Savings interest calculations remain pending. Linear tools were unavailable, so this specification remains local.

## Confirmed direction

- Membership fees are yearly. They are separate from the member's savings.
- Each member has a savings account showing their accumulated money.
- Members can enroll in a savings scheme. Its contribution amount is the same for everyone enrolled in that scheme.
- Savings policies are global to the society. Administrators create them independently of members, and assign members by choosing from the existing policies. Assignments reference the shared policy; they do not duplicate its terms.
- The initial monthly contribution is INR 200. The amount and due date must be configurable. The society has not supplied a due date, so no date is approved by this specification.
- Members may deposit money at any time, including extra amounts. The savings account is separate from the scheme's monthly contribution schedule.
- Withdrawals are required. This records the requested product behavior, not a conclusion about legal requirements.
- Missed contributions and unpaid portions of partial contributions carry forward to subsequent months.
- Deposits pay the oldest unpaid contribution first. Extra amounts prepay future months.
- Withdrawals reduce the savings balance but do not reopen fulfilled contributions, including prepaid months.
- Actual deposits increase the savings balance. Expected contributions alone do not.
- The initial savings interest rate is 4% per year and must be configurable. The calculation basis and crediting frequency still need confirmation.
- Loan interest, savings interest and yearly membership fees must have configurable settings. Supported calculation methods require approved rules and expected-result tests; configuration must not silently reinterpret historical postings.
- Membership fees, savings balances and loan balances remain separate. Do not automatically offset them or reinterpret existing dues as deposits.

## Implemented increment

1. New members default to yearly membership. Legacy monthly terms and posted history remain available and unchanged. Review existing monthly arrangements explicitly before conversion.
2. Add savings schemes and member enrollment with effective dates. Preserve the terms used for historical postings when a policy changes.
3. Record deposits and withdrawals with member, amount, actual transaction date and reference. Retain operator identity, stable record IDs and protection against duplicate retries. Reject withdrawals exceeding available posted funds; no overdraft is proposed.
4. Show each member's deposits, withdrawals and posted savings balance. Show required contributions, amounts paid, pending amounts, overdue amounts and future prepayments separately. Interest remains visibly uncalculated.
5. Add savings to the member overview, full SQLite backup/restore and complete Excel export, with reconciliation tests.
6. Enable interest calculations only after the owner approves the rules and a worked example with independent expected results.

Keep application and financial operations independent of WPF. A savings receipt must not create a membership payment or loan repayment. A screen read must not create a deposit or interest posting.

## Configurable terms and history

Separate the savings account, savings scheme, dated policy versions, member enrollment and monthly contribution records. Scheme enrollment defines expected contributions; transactions define money actually held for the member. Contribution allocation records explain which deposits fulfilled which months without posting the same money twice.

The Society savings policies window is available without a selected member, including when the member register is empty. Member accounts offer Assign savings policy with an explicit selection from the available global policies and a first contribution month. The form displays the applicable dated terms. Staff can inspect global policies; only administrators can create, change or assign them.

An administrator should be able to configure the contribution amount, due date and annual savings rate. Use dated changes so prior periods retain their terms. Rate-change behavior for already accumulated savings requires approval as part of the interest policy.

Membership fee amounts and due dates already use dated policies. New membership arrangements should use yearly billing. Existing monthly records must remain intact until explicitly reconciled.

Loan rates are already entered per loan and fixed at approval under the approved loan policy. Configurable terms for new loans must preserve existing approved terms and calculation versions. Alternative calculation methods remain unavailable until their rules and examples are approved.

Do not expose arbitrary editable formulas. Settings should select supported, tested rules. The 4% annual savings rate can be recorded while interest posting remains unavailable.

## Approved contribution example

This example intentionally excludes interest and uses complete calendar months. It does not assume a due date or a first-month proration rule.

- January requires INR 200. A deposit of INR 100 leaves INR 100 pending and an account balance of INR 100.
- February requires another INR 200. Before any further deposit, total pending contributions are INR 300.
- A February deposit of INR 500 raises the account balance to INR 600.
- Allocate INR 100 to January, INR 200 to February and INR 200 to March. January and February are paid; March is prepaid.
- A subsequent withdrawal of INR 150 reduces the account balance to INR 450. All three contributions remain fulfilled.

The owner approved both allocation and withdrawal behavior. Tests assert literal expected balances and allocations independently of the implementation. A deposit is counted once in the savings balance; its allocations only describe contribution fulfillment.

## First-version boundaries

- One savings account per member, with optional enrollment in one scheme. Multiple members can join a scheme. Transfers and ending an enrollment need a later workflow.
- An administrator explicitly chooses the first full contribution month. There is no inferred first-month proration. Deposits before enrollment remain savings and are not retroactively allocated.
- Due days 1 to 28 are configurable and include that day. The form requires an explicit due day. Month-end deadlines are deferred rather than silently clamped.
- Policy revisions start in a future calendar month and after all already allocated contribution months. A rate is recorded with each version but earns no interest until a calculation policy is approved and implemented.
- Deposits and withdrawals use actual transaction dates in chronological order per account. Future-dated transactions, overdrafts and silent corrections are rejected. A deposit that would allocate more than 100 years is rejected for review.
- Repeated transaction identifiers with identical details return the original entry; changed details are rejected. Savings and audit records save in one transaction with a conflict check.
- SQLite schema 5 adds an append-only savings journal. Backup validation replays its allocations and checks balances and member links. Upgrades retain a pre-upgrade copy. Exports add Savings accounts, Savings policies, Savings enrollments, Savings transactions and Savings allocations.

## Decisions still needed

- Interest-bearing balance convention, deposit effective date, day-count basis, rounding, credit dates and whether credited interest earns interest.
- Whether a savings rate change applies prospectively to existing balances, and which effective date controls contribution amount changes.
- Handling a due day absent from a short month before offering due days 29 to 31.
- Enrollment closure, scheme transfers, automated first-month proration and whether future interest credits fulfill contributions.
- Closure payouts and any society-specific withdrawal limits. No lock-in period, maturity or withdrawal penalty is implemented.
- Backdated entries, corrections and behavior after an interest period is closed.
- Yearly membership fee amount and whether an Indian financial-year cycle is needed in addition to the existing calendar-year and member-anniversary options.
- Treatment of any existing monthly membership records. Preserve them until their meaning and conversion are explicitly agreed.

The approved loan calculation policy does not automatically apply to savings. The worked savings example should cover multiple deposits, a late or partial contribution, a year boundary, rounding, and withdrawals or extra deposits if permitted.

## Validation before release

Test deposits, duplicate retries, dated balances, permissions, policy history, backup/restore and Excel reconciliation. Once interest rules are approved, add independent literal expected-result tests before enabling postings. Verify yearly membership, savings and loans together in the real Windows application using synthetic records.
