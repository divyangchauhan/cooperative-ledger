---
status: accepted
supersedes: storage location in ADR 0002
---

# User-selected ledger folder

On 8 December 2026, the owner chose an explicit ledger folder instead of AppData after Microsoft rejected the Store package's unvirtualizedResources capability. Staff create or open a ledger on a local fixed drive outside AppData and the installation directory. The app remembers the choice as disposable app settings, while the ledger and its safety copies survive uninstall.

Missing folders return to the chooser without creating an empty replacement. Existing AppData records can be copied through SQLite backup into a chosen empty folder; the source remains intact and staff must stop using the old copy. The package keeps ordinary full-trust desktop access and removes the AppData virtualization exception. All other decisions in ADR 0002 remain unchanged.
