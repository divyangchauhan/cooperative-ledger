# Approved monthly loan calculation policy and worked example

Approved by the owner on 4 December 2026. Policy identifier: `monthly-principal-v1`. The [research note](../research/indian-bank-loan-rules.md) links official bank and RBI documents and distinguishes product terms from regulatory requirements. Yearly interest due dates and fees remain pending.

## Approved rules

- Fix the approved annual rate for the loan. Calculate daily interest on that day's closing principal. Disbursements add principal before accrual; cleared principal repayments reduce it before accrual. A full principal repayment earns no principal interest that day.
- Use actual calendar days divided by 365 in ordinary years and 366 in leap years. Split at year boundaries. Bank documents support more than one convention; this is the approved society choice.
- Sum unrounded daily amounts and post interest at calendar month end. Round the posting once to the nearest paisa, with exact half-paisa ties upward. Do not carry discarded sub-paisa fractions into the next posting.
- Keep posted unpaid interest separate from principal. It does not earn interest. This preserves the owner's earlier requirement; Indian banks can instead contract for interest on unpaid interest.
- For this monthly example, each installment is due on the first of the following month. Its amount includes the previous month's posted interest, with the remainder assigned to principal. Unpaid amounts become overdue after the due date. No weekend or holiday shift is assumed.
- Allocate receipts to the oldest due installment first, interest before principal within that installment. After all due installments are settled, apply a designated extra amount to principal on the receipt's effective date. Accrued but unposted interest remains payable at its next due date and is not deducted from this extra principal payment.
- Keep the agreed installment amount after extra principal and shorten the term. Reduce the final payment to the exact remaining principal plus posted interest. Preserve earlier installments and payment allocations.
- Leave automatic late fees and prepayment charges disabled. Their amounts, grace periods, tax treatment and allocation priority have not been supplied.

Cleared receipts only are assumed here. Cheque clearance, reversals and backdated corrections need their own rules before those operations are enabled. Yearly repayment also needs an explicit interest due-date policy; monthly posting does not automatically make interest due monthly. Neither issue blocks recording already approved loan terms.

## One monthly loan

Principal INR 100,000.00. Approved and disbursed on 1 January 2026. Fixed annual rate 12%. Installments of INR 5,000.00 are due on 1 February, 1 March, 1 April and the first of each subsequent month until payoff. These are agreed amounts for the example, not an EMI calculated from an assumed original tenure.

All figures below are INR. Posted debt means principal plus posted unpaid interest. It excludes the month's unposted accrual. Remaining installment amounts are part of that debt, not an additional charge.

| Date | Event | To interest | To principal | Principal after event | Posted unpaid interest | Posted debt | Unpaid due installment |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 Jan 2026 | Disburse 100,000.00 | 0.00 | 0.00 | 100,000.00 | 0.00 | 100,000.00 | 0.00 |
| 31 Jan | Post January interest 1,019.18 | 0.00 | 0.00 | 100,000.00 | 1,019.18 | 101,019.18 | 0.00 |
| 1 Feb | First installment becomes due | 0.00 | 0.00 | 100,000.00 | 1,019.18 | 101,019.18 | 5,000.00 |
| 10 Feb | Late payment 5,000.00 | 1,019.18 | 3,980.82 | 96,019.18 | 0.00 | 96,019.18 | 0.00 |
| 28 Feb | Post February interest 895.68 | 0.00 | 0.00 | 96,019.18 | 895.68 | 96,914.86 | 0.00 |
| 1 Mar | Second installment due; partial payment 500.00 | 500.00 | 0.00 | 96,019.18 | 395.68 | 96,414.86 | 4,500.00 |
| 15 Mar | Pay arrears 4,500.00 and extra principal 10,000.00 | 395.68 | 14,104.32 | 81,914.86 | 0.00 | 81,914.86 | 0.00 |
| 31 Mar | Post March interest 899.78 | 0.00 | 0.00 | 81,914.86 | 899.78 | 82,814.64 | 0.00 |
| 1 Apr | Pay next installment 5,000.00 | 899.78 | 4,100.22 | 77,814.64 | 0.00 | 77,814.64 | 0.00 |

The February installment is overdue from 2 February until the 10 February receipt. The INR 4,500.00 remainder of March's installment is overdue from 2 March until the 15 March receipt. Principal outstanding is never the same as overdue installments. No penalty is added in this example.

## Independent arithmetic

January has 31 closing balances of INR 100,000:

`100000 × 0.12 × 31 / 365 = 1019.178082...`, posted as **1,019.18**.

February has nine days before the late payment and nineteen days at the reduced principal, including the payment day:

`(100000 × 9 + 96019.18 × 19) × 0.12 / 365 = 895.681453...`, posted as **895.68**.

The INR 500 partial payment clears only part of that posted interest. It leaves INR 395.68 unpaid and does not reduce principal. On 15 March, INR 14,500 pays that interest, the INR 4,104.32 overdue principal component, and INR 10,000 extra principal.

March has fourteen days at INR 96,019.18 and seventeen days at INR 81,914.86:

`(96019.18 × 14 + 81914.86 × 17) × 0.12 / 365 = 899.776813...`, posted as **899.78**.

The unpaid INR 395.68 never enters the interest-bearing balance. January's unpaid interest also does not earn interest while February's payment is late.

These amounts were checked with decimal arithmetic outside application code. Tests now assert the literal expected postings and allocations above. Further expected-result cases cover leap days, year boundaries, rounding, final settlement and multiple overdue installments. Any later fee or yearly-repayment policy needs its own approved examples.

## Effect on the term

Assuming all later INR 5,000 installments arrive on their due dates under these same rules, the INR 10,000 extra principal brings the final payment forward from 1 December 2027 to 1 October 2027. The final payment is INR 15.14 instead of INR 2,138.09. Total interest is INR 10,015.14 instead of INR 12,138.09, a saving of INR 2,122.95.

The comparison keeps the same late February payment and partial March payment. Without the extra principal, the 15 March receipt is INR 4,500 to clear arrears. With it, the receipt is INR 14,500. The small final residual is collected, not silently written off. The independent expected outcomes above now pass against the monthly loan engine.
