# Cooperative Ledger

The society keeps records of its members, yearly membership fees, member savings and disbursed loans. Staff maintain those records.

## Language

**Member**
A person enrolled in the society, identified by a Member ID. Members do not sign in.

**Member ID**
The text identifier in the society's register, including any leading zeros. Its suitability as a historical import identifier remains unconfirmed.

**Staff account**
An individual operator's username and password for working in the ledger.

**Staff role**
An operator who maintains members and membership dates, posts dues, records payments and disbursed loans, and records savings deposits and withdrawals.

**Administrator role**
An operator who can also manage staff access, reset staff passwords, restore backups, change policies and run imports.

**Loan**
A record of money the society has already approved and disbursed to a member.

**Original principal**
The amount originally disbursed for a loan. It stays fixed even after repayments.

**Assessment**
A membership charge for a member and billing period, preserved when future fee rates change.

**Membership fee**
The yearly charge for membership of the society. Paying it does not add to the member's savings balance.

**Savings account**
The record of money a member has accumulated with the society, separate from membership fees and loan debt.

**Savings scheme**
A society-wide savings policy defining the same monthly contribution amount and due date for its assigned members, together with their savings interest rules. Members select from the available shared policies; each member's account remains separate.

**Savings enrollment**
The assignment of an existing society savings policy to a member, starting with a specified contribution month.

**Savings contribution**
The amount a member is expected to deposit each month under their savings scheme. An expected contribution is separate from money actually received.

**Savings deposit**
Money received from a member and credited to their savings account.

**Savings withdrawal**
Money paid out to a member from their savings account, reducing their savings balance.

**Pending savings contribution**
The unpaid part of a required monthly contribution, carried forward until fulfilled. It is not money already held in the savings account.

**Savings contribution allocation**
The part of a deposit that fulfills a monthly contribution, applied to the oldest unpaid month first and then future months. A later withdrawal does not reopen that contribution.

**Savings interest credit**
Interest posted to a member's savings account under the applicable savings scheme.

**Membership term**
The member's active membership dates, separate from the original joining date. The end date is inclusive and may be left open.

**Calendar billing**
Yearly membership billing aligned to a calendar year.

**Anniversary billing**
Yearly membership billing anchored to the member's membership start date. Charges are due on the period start date.

**Prorated fee**
The period fee multiplied by the member's active calendar days divided by all calendar days in that period. The final charge rounds to the nearest paisa.

**Principal outstanding**
The loan principal still unpaid, separate from overdue installments and posted interest.
