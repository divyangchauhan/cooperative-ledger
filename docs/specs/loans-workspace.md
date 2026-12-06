# Loans workspace, option B

The owner selected option B from the loans prototype and requested implementation with the same appearance on 4 December 2026. This authorizes the desktop UI change. The accepted monthly policy and its worked examples remain unchanged.

## Navigation and appearance

The Loans workspace opens a full-width white register card. It has a reference/name/Member ID search, status filter, original principal column, status badges and an Open loan action per row. The top action opens the disbursement form with its member picker inside the form.

Opening a row replaces the register with a centered loan card, up to 900 device-independent pixels wide. Back preserves the register search, filter and selected row. Each loan retains its last viewed balance date. The loan card shows the member and reference, three separate balances, the closed-month notice, payment and posting actions, and flat Installments, Posted history and Loan terms tabs. Receipt history includes saved interest, installment principal and extra principal allocations.

Match the prototype's existing Arial and Georgia typography, green ink, paper background, white panels, pale status badges, rounded buttons and thin table rules. Keep the existing desktop palette. At the minimum 980 by 660 window, the loan card scrolls. Its heading, actions, tables and terms remain reachable.

## Production details

- Balance dates remain editable. The register filters use balances at its selected date. The loan card has its own date and refresh action.
- No posted debt replaces the prototype's Paid label because unposted interest may still need review. A zero posted balance disables a further receipt until a refresh shows debt.
- Unsupported yearly terms and unconfigured loans show their recorded terms without invented balances. Payment and posting stay disabled. Administrators can enable the existing policy only for eligible terms.
- The receipt dialog accepts a real amount, date and reference. It shows the balance date, a chronology warning, validation feedback and stationary Save and Cancel buttons.
- The disbursement form retains all existing fields, including independent interest posting frequency, the optional first installment and agreed amount together, and notes. Rates retain their recorded precision.
- Member details keeps its modal loan shortcut and uses the same detail control. Existing application operations own every write and balance calculation. This change adds no new financial formula or database schema.

## Verification and tracking

Use synthetic records from the approved monthly worked example. Check the actual register, full detail card, history, terms and receipt form against the selected HTML prototype. Verify navigation and unsupported states in WPF and run the real Windows loan journey through UI Automation.

Linear is unavailable in this session. This local spec records the approved scope; no Linear ticket was created. The implementation is on feature/loans-workspace-b, based on main after membership PR 4. The owner requested a PR after the implementation and visual verification.
