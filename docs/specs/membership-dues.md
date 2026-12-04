# Membership dues

The owner confirmed configurable fees and due days, full or prorated partial periods, individual membership dates, and a calendar or anniversary basis per member. On 3 December 2026 the owner confirmed actual calendar days, inclusion of the first active day, nearest-paisa rounding, and anniversary due dates at the period start. A third partial-period option remains unspecified. Linear is unavailable, so this spec remains local.

## Implemented rules

- Membership has an inclusive start and optional inclusive end. Joining date remains a separate register field. Start cannot precede joining date.
- Each member chooses monthly or yearly frequency and calendar or anniversary basis. Existing members initially use their joining date, no end date, monthly frequency and calendar basis. The operator can change these before billing.
- Calendar monthly periods run from the first to last day of a month. Calendar yearly periods run from 1 January through 31 December. The configured due day falls in the period's first month, initially day 1. Days beyond the month's length clamp to its last day.
- Anniversary periods anchor to the membership start. The next boundary comes from the original anchor, so a 31 January anchor produces 29 February and 31 March boundaries in 2024. Yearly 29 February anniversaries use 28 February in non-leap years. The period ends the day before its next boundary. Anniversary charges are due on the period start, regardless of the calendar due-day setting.
- A society-wide policy sets monthly and yearly fees, a calendar due day and FullPeriod or Prorated treatment. Policies are immutable and have unique effective dates. Use the latest policy effective on or before the period start. Reject billing if no policy covers the period. Do not invent a default fee.
- FullPeriod charges the entire fee when the member is active for at least one day. Prorated multiplies the fee by inclusive active days divided by all calendar days in the period. Round once to the nearest paisa, with midpoint values rounded up. Persist integer paise.
- Post assessments with the policy identity, dates, amount and versioned calculation details. Keep posted records unchanged when policies or membership dates change. Repeating the same member/period returns its original charge without a second audit entry. Reject overlapping periods after a membership-date or frequency change.
- Payments name an assessment, received date, amount and optional receipt reference. Stable operation IDs make a retry idempotent. Reject amounts with more than two decimal places, zero/negative payments and payments above the remaining balance. Partial payments leave the remainder open.
- Show assessed, paid, outstanding and overdue amounts by member and period. The balance date includes payments received on or before that date. An unpaid amount becomes overdue the day after its due date. This is a balance display, not a historical statement or late-fee calculation.
- Year and past dues shows all periods through the balance date, or filters by period start year. Pending only hides paid periods. Report unpaid/overdue posted counts and assessed, paid, outstanding and overdue totals. Keep earlier-year unpaid totals visible beside a year filter. A yearly anniversary period belongs to its start year.
- Show unposted periods separately, with estimates under current membership terms and effective fee policies. Do not treat unposted estimates as posted balances, or missing historical fees as zero. Stop generating proposed periods at the membership end or balance date. Flag overlaps after term changes for review, and preserve the original posted records. Reading history writes nothing. Open selected period returns to the existing posting/payment actions.
- Staff can maintain membership, post charges and record payments. Only administrators can add fee policies. Permissions live in the application layer.
- If the selected period has no applicable fee policy, show the required effective date before the operator tries to calculate. Tell staff to sign in as administrator for fee setup. Disable calculation and posting until the inputs and policy are valid. Calculating previews a charge; posting adds it to the ledger.
- Backup/restore includes every financial record. Excel exports include policy history, original assessments, payment allocations to assessments and audit history. Credentials stay out of exports.

## Independent expected results

These examples use synthetic amounts derived from the confirmed day-count rule. They are not the society's actual fee schedule or an approved loan example. Expected amounts are literal test values, not calculated by the production calculator.

| Example | Expected charge |
| --- | --- |
| Monthly INR 310, active 16 to 31 July, prorated | INR 160.00 for 16 of 31 days |
| Same July membership, FullPeriod | INR 310.00 |
| Monthly INR 290, active 10 to 29 February 2024 | INR 200.00 for 20 of 29 days |
| Yearly INR 3,660, active 1 July to 31 December 2024 | INR 1,840.00 for 184 of 366 days |
| Monthly INR 100, active only 31 July | INR 3.23 |
| Monthly INR 310, membership ends 10 July | INR 100.00 for 10 of 31 days |
| INR 160 assessed, INR 60 paid | INR 100 outstanding; a further INR 100.01 is rejected |
| Anniversary period 15 August to 14 September | Due 15 August |

## Deferred

Automatic generation across a date range, late fees, the owner's third partial-period option, adjustments and payment reversals are not implemented. Existing assessments cannot be edited or deleted through the application. Review dates and amounts before posting. Financial corrections need an explicit adjustment design before real ledger rollout.

Loans still need the approved worked example described in the foundation spec. Historical imports still need the workbook and stable source identifiers. Statements still need date-range opening balances, A4 preview/printing, PDF and page-break validation.
