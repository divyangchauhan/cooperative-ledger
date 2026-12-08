# Ledger folder verification, 8 December 2026

Version 1.0.1 replaces the previous AppData storage decision with an explicit local folder. The MSIX declares runFullTrust only. It has no unvirtualizedResources capability or file-system virtualization exceptions. The first Store submission failed policy 10.6.3 on 7 December; this replacement has not been submitted.

## Environment and candidate

Windows 11 Home Single Language x64, build 10.0.26300, at 200 percent scaling. SDK 10.0.404, packaged .NET runtime 10.0.15 and Windows SDK packaging tools 10.0.26100.0. Both architectures were tested on this x64 host.

Unsigned candidate: `artifacts/msix/20261208-213944-8d3021/CooperativeLedger-1.0.1.0.msixbundle`.

SHA-256: `441FF9C66D577B3FE39864486CC4E9B8D3800852E23BB723FE547FE237C4B8A0`.

The adjacent SHA256.json records the individual packages. Local installation uses separately signed copies, leaving the Store upload unchanged.

## Automated and Windows results

- Release solution build passed with zero warnings and errors. All 107 application tests and 54 WPF interaction/layout checks passed. Logs: `artifacts/location-final-build.log` and `artifacts/location-final-tests.log`.
- Storage tests cover remembered locations, missing files, corrupt preferences, prohibited paths, folder locks, failed migration rollback and committed WAL records. Migration retains original database bytes and credentials. Financial rules and their expected-result tests are unchanged.
- MakePri and MakeAppx validated the final x64 and x86 packages and bundle. Log: `artifacts/location-final-package.log`.
- The installed x64 candidate passed the existing 70 Windows workflow checks, including members, dues, monthly loans, accounts, native backup/export dialogs, restore, restart and damaged-database recovery. Log: `artifacts/location-regression-ui.log`. This run preceded the final one-line change that scrolls location errors into view.
- The final installed x86 package passed 14 folder-selection checks. These cover cancellation without settings, refused AppData and nonempty destinations, the native folder picker, chosen-folder creation, remembered credentials, moved-folder recovery, signed-out switching, AppData migration and refusal while an unpackaged process holds the source lock. Log: `artifacts/location-x86-ui.log`. Evidence: `artifacts/windows-ui-20261208-214033`.
- The final x64 bundle installed with the staged desktop assembly's exact hash. It passed the same 14 folder-selection checks and the Store smoke workflow, including members, dues, a monthly loan, savings, backup/export and the embedded privacy policy. Logs: `artifacts/location-final-x64-ui.log` and `artifacts/location-final-store.log`. Evidence: `artifacts/windows-ui-20261208-214230` and `artifacts/windows-ui-20261208-214247`. The five listing screenshots in assets were refreshed from this final installed build.
- An installed x64 candidate passed uninstall/reinstall retention. The chosen database kept its SHA-256 hash and reopened with the original credentials and member. The final x86 package also left its chosen database unchanged on uninstall; the final x64 bundle reopened that ledger with a fresh isolated preference folder. Logs: `artifacts/location-retention.log` and `artifacts/location-final-retention.log`.
- Windows accepted the update from the installed 1.0.0.0 bundle to the initial 1.0.1.0 bundle. An attempt to update that bundle with an individual MSIX failed 0x80073CF3. Use the bundle for bundle updates. The full synthetic AppData migration workflow was tested after installation, not as an unattended upgrade of a real default ledger.
- All app interaction used synthetic data and isolated preferences through package activation. The existing real AppData database was never opened by the app. Its SHA-256 stayed `819D3F4B737F8E5133A1EAC50592FFE1749059479FD27CBBCF897BB09F0D7D67`.

The [first-launch capture](../reviews/ledger-location/first-launch.png) shows the final installed x86 app at 200 percent scaling. It is an unmodified client-area capture. The chooser retains the desktop palette and typography, scrolls its content and keeps Cancel and Continue at the bottom.

## Remaining release work

WACK remains unrun because its earlier launch required elevation. No WACK or Microsoft certification pass is claimed. Windows 10, native 32-bit Windows, a clean machine without developer prerequisites, Narrator, high contrast and a complete keyboard-only workflow remain untested.

The package, revised privacy text, What's new and reviewer notes still need a replacement Partner Center submission. The public support URL remains the repository's Issues page. Linear was unavailable, so `docs/specs/ledger-location.md` records the scope locally.
