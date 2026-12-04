# Loans option B visual check

Compared the selected HTML prototype with the implemented WPF controls on Windows 11 build 26300. These captures use synthetic records from the approved monthly example as of 15 March 2026.

- [Register](register.png) shows the full-width table, search, status filter and row actions.
- [Detail card](detail.png) shows the full scroll content with principal, posted interest, overdue installments, closing notice and installment rows.
- [Receipt](receipt.png) shows the real editable form. The receipt date defaults to today; the balance date is stated separately.
- [Minimum window](minimum-window.png) shows the scrolled card at 980 by 660.

Preserved the prototype's card proportions, Arial/Georgia typography, green palette, badges, rounded buttons, thin table rules, summary strip and tab layout. The production screen adds balance-date controls and uses No posted debt instead of asserting full settlement. Native Windows date and dropdown controls retain their operating-system appearance.

See ../../validation.md for the build, application tests, WPF checks and native Windows UI results. The complete detail image renders a WPF element directly; it is not a desktop screenshot. The separate native test captures include the actual Windows app and its title bar.
