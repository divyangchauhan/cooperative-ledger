# Indian bank loan calculation practices

Researched 4 December 2026. Primary sources only. This note proposes rules for review; it does not approve a calculation policy or change the accepted desktop requirements.

The owner subsequently approved the [monthly calculation policy and worked example](../specs/loan-calculation-proposal.md) on the same day. That decision resolves the monthly choices below. This research note retains the evidence and alternatives; yearly due dates and fees remain undecided.

## Recommendation

Keep the approved fixed annual rate, daily closing principal calculation and separate monthly interest postings. There is direct cooperative-bank precedent for fixed-rate, daily-reducing loans with monthly rests. There is no single Indian banking convention that settles every remaining choice. In particular, bank contracts differ on day count, allocation and charges.

For this society, I recommend actual calendar days with a 365-day denominator in ordinary years and 366 in leap years, principal-only accrual, and rounding the monthly posting once to the nearest paisa with half-paisa rounded up. These are proposed society rules. The research does not establish that RBI requires them. Keep unpaid interest and late fees outside principal. Make repayment frequency independent of interest posting frequency.

## What the sources establish

### Fixed rate and daily reducing balances

Saraswat Co-operative Bank's personal-loan terms specify a fixed sanction-letter rate, daily reducing balances and monthly rests. Its repayment section uses monthly installments and requires payment of any residual balance before closure. This is a close precedent for the chosen rate and accrual basis, but it does not establish a rule for yearly repayments. [Saraswat personal-loan terms, sections 2 and 3, page 1](https://www.saraswat.bank.in/Assets/Most%20Important%20Terms.pdf).

SBI's home-loan terms also describe daily reducing balances and monthly rests, with a floating rate. The rate type is product-specific. Neither phrase alone supplies all the implementation details for this ledger. [SBI home-loan terms, interest section](https://homeloans.sbi/downloads/Terms-and-Conditions.pdf).

### Day count and payment-day boundaries

Axis Bank's 2026 term-loan agreement gives a formula using end-of-day outstanding and 365 days, or 366 for a leap year. Its preceding sentence says 365 days, so the explicit leap-year formula is the stronger evidence but the drafting is imperfect. [Axis Bank agreement, clause 5.1, page 5](https://www.axis.bank.in/docs/default-source/download-document/personal/loans/gss-term-loan-agreement-ccd-5.pdf).

DCB Bank's JLG loan agreement explicitly uses 365 days irrespective of leap year. This is evidence against treating actual/366 as universal. [DCB JLG agreement, page 8](https://www.dcbbank.com/dcb/assets/2024-09/JLG-Loan-Agreement.pdf).

RBI's 29 April 2024 circular rejects interest charged before actual disbursement, charging a whole month when a loan was outstanding for only part of it, and charging on principal without accounting for installments collected in advance. It addresses commercial banks, urban and rural cooperative banks, and specified non-bank lenders. It does not specify a universal denominator or resolve every same-day receipt cutoff. [RBI charging-of-interest circular, paragraphs 2 to 5](https://www.rbi.org.in/scripts/FS_Notification.aspx?Id=12678).

Proposed interpretation of the project's closing-principal requirement: apply effective-dated disbursements and principal repayments before calculating that day's interest. Include a disbursement day when principal remains at close; give a principal repayment its benefit that day. Full principal repayment leaves zero principal interest for that day. Split periods at year boundaries. Decide when a cheque becomes effective, how reversals work, and whether backdated entries require corrective postings.

### Monthly posting and unpaid interest

Monthly posting and compounding are separate decisions. RBI's current UCB directions permit contractual-rate interest on unpaid interest, including unpaid EMI. They prohibit interest on penal charges. Therefore, a principal-only calculation is not a complete reproduction of every bank's monthly-rest loan. [RBI UCB responsible-business-conduct directions, paragraph 257](https://www.rbi.org.in/scripts/NotificationUser.aspx?Id=13013&Mode=0).

Preserve the accepted principal-only requirement. Post monthly interest to its own balance and exclude it from subsequent accrual. Do not silently capitalize it. For yearly repayment, specify whether monthly posted interest is due monthly or only at the yearly installment date. Posting something does not by itself make it overdue.

### Rounding

The evidence does not support calling paisa rounding a universal bank rule. ICICI's published term-loan terms round monthly installments upward to a whole rupee. This is an older, product-specific document, last updated 14 January 2020. [ICICI term-loan terms, repayment provisions](https://www.icici.bank.in/personal-banking/loans/term-loan-terms-conditions).

RBI's historical 2012 customer-service circular instructed nearest-rupee rounding for transactions, including interest on advances, with 50 paise rounded upward. This is historical evidence, not a finding that this circular currently governs this housing society. [RBI customer-service circular, section 30.4](https://rbi.org.in/Commonman/English/Scripts/Notification.aspx?Id=1041).

Use decimal arithmetic and retain sub-paisa precision during accrual. Proposed posting policy: sum the month's unrounded daily interest, then round once to two decimals. Explicitly decide whether fractions carry into later months and how the last installment settles a residual. Currency storage precision and the rounding of a posted charge are different choices.

### Payment allocation and partial installments

Axis Bank explains oldest-due-first allocation when determining overdue age, and its example leaves a partially paid installment outstanding. That supports the accepted partial-installment behavior. It does not by itself settle the order of interest, principal and charges within a due amount. [Axis Bank agreement, page 27](https://www.axis.bank.in/docs/default-source/download-document/personal/loans/gss-term-loan-agreement-ccd-5.pdf).

ICICI's cited terms reserve allocation discretion. Axis Finance, a separate non-bank lender, provides a useful warning about copying templates: clause 13.3 lists overdue interest, penal charges, other charges, then principal, but its adjacent example puts principal before charges. This document cannot settle an unambiguous allocation rule for us. [ICICI allocation provision](https://www.icici.bank.in/personal-banking/loans/term-loan-terms-conditions), [Axis Finance mortgage agreement, clause 13.3, page 12](https://www.axisfinance.in/docs/default-source/form-centre/agreement/mortgage-loan-agreement/ml-loan-agreement-english-01012026.pdf).

Proposed default: clear oldest due installments first; within each, pay its unpaid interest before its principal. Keep fees as separately identified liabilities and decide their payment priority explicitly. Store each payment's actual allocations. A receipt must not mark an installment paid while any required component remains unpaid. A designated principal prepayment needs a separate rule for existing arrears and accrued but unposted interest.

### Extra repayments and tenure

ICICI's home-loan FAQ says part payments reduce principal and may reduce the EMI burden or tenure. It also describes higher payments as a way to reduce tenure. This supports term shortening as a product choice, not a compulsory allocation policy. [ICICI home-loan FAQ, part-payment and higher-EMI questions](https://www.icici.bank.in/personal-banking/loans/home-loan/faqs).

Proposed choice: once the agreed due amounts are settled, apply designated extra principal on its effective date, keep the installment amount steady, and recalculate the remaining count and final installment. Preserve already posted installments and allocations. If yearly or unusually small installments cannot cover the agreed interest obligations, require a policy decision rather than generating a misleading payoff date.

### Penal charges, grace and prepayment charges

For UCBs, RBI requires a penalty to be a separate charge rather than an increase in the interest rate. It prohibits interest on that charge and fresh penalties on earlier unpaid penalties. The policy must be disclosed. [RBI UCB directions, paragraph 257](https://www.rbi.org.in/scripts/NotificationUser.aspx?Id=13013&Mode=0).

Grace periods are product terms. Saraswat's cited terms describe penal charges from default until regularization. HDFC's personal-loan page describes a seven-calendar-day grace period. Do not turn either into a society default without approval. A grace period for a fee should be separate from the installment's due date and unpaid balance. [Saraswat terms, section 4](https://www.saraswat.bank.in/Assets/Most%20Important%20Terms.pdf), [HDFC personal-loan charges, delayed-payment FAQ](https://www.hdfc.bank.in/personal-loan/interest-rates-and-charges).

RBI's 2025 prepayment directions apply to loans sanctioned or renewed from 1 January 2026. For covered lenders, floating-rate non-business loans to individuals have no prepayment charge, including partial payments and without a lock-in period. Other cases depend on approved policy, with disclosure requirements. This does not establish a blanket exemption for our fixed-rate loans. [RBI prepayment directions, paragraphs 3 to 9](https://rbi.org.in/Scripts/BS_CircularIndexDisplay.aspx?Id=12878).

## Applicability and evidence limits

The current UCB directions define their scope as urban cooperative banks under the Banking Regulation Act. The repository identifies a housing cooperative society, not a licensed bank. Applicability has not been established. Confirm its registration, state law, bylaws and lending authority before claiming regulatory compliance. [RBI UCB directions, paragraph 3](https://www.rbi.org.in/scripts/NotificationUser.aspx?Id=13013&Mode=0).

The current UCB consolidation is dated 28 November 2025 and marked updated 1 July 2026. Its paragraphs 257 and 260 to 261 corroborate the penalty and prepayment distinctions above. Earlier RBI circulars explain the history; the consolidation matters for current UCB scope.

SBI and DCB PDF direct opens failed during research; the findings above use indexed extracts of their official URLs. The original RBI FAQ URL returned no records; its official systemhealth mirror had indexed answers consistent with paragraph 257, which was read directly. No COVID moratorium example, deposit-interest formula or third-party calculator supplies a general loan rule here.

## Proposed synthetic example, not approved

This example checks arithmetic independently of application code. It assumes calendar-year actual/365-or-366, closing principal, no compounding, no fees, and monthly rounding to paisa without carrying the discarded fraction.

- Disburse INR 100,000 on 1 February 2028 at 12% annually.
- Apply a designated INR 10,000 principal prepayment on 15 February. This assumes policy permits principal prepayment before month-end interest posting.
- February has 14 closing balances of INR 100,000 and 15 of INR 90,000.
- February interest is `100000 * 0.12 * 14 / 366 + 90000 * 0.12 * 15 / 366`, equivalently `330000 / 366`, or INR 901.64 after rounding. A fixed 365 denominator instead produces INR 904.11.
- Assume February's interest becomes due on 1 March. A late INR 500 payment on 10 March pays only that posted interest. INR 401.64 remains unpaid; principal remains INR 90,000. No penalty is implied.
- March interest is `90000 * 0.12 * 31 / 366`, or INR 914.75. At 31 March, posted unpaid interest totals INR 1,316.39 and principal remains INR 90,000. Unpaid interest did not earn interest.

The installment schedule is deliberately unspecified. These amounts do not establish a monthly EMI or yearly repayment amount. Additional approved examples must cover partial principal installments, arrears allocation, fees and the shortened final term.

## Decisions still needed

1. Approve the denominator and effective-date boundaries, including cheque clearance, same-day closure and backdated corrections.
2. Confirm principal-only accrual despite the bank precedent for interest on unpaid interest. Decide when monthly interest becomes due for yearly repayments.
3. Approve posting precision, half-paisa ties, fractional carry and final-settlement rounding.
4. Approve allocation priority across installments, interest, principal and fees. Decide how designated extra principal interacts with arrears and unposted interest.
5. Define installment sizing, first and last periods, due-day handling in short months, and holiday treatment. Approve keeping installments steady after prepayment.
6. Approve late-fee basis, grace period, start/end boundaries, caps, waivers and any prepayment charge. No fee amount follows automatically from this research.
7. Approve worked examples before enabling financial posting. Tests should use independently calculated expected amounts, including leap days, year boundaries, partial/late payments and final payoff.

The research removes the need for the owner to invent bank precedents. It does not replace approval of the society's chosen rules. This local note has no new Linear ticket; tracking remains with the parent implementation task.
