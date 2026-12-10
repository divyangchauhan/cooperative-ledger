# Microsoft Store release preparation

The app name was reserved through Partner Center on 6 December 2026. Submission 1, ID 1152921505702616375, failed certification on 7 December under policy 10.6.3 for unvirtualizedResources. Version 1.0.1.0 removes that capability and uses user-selected ledger folders. This replacement has not been submitted. See verification.md for the evidence and remaining validation limits.

- Product: https://partner.microsoft.com/en-us/dashboard/products/9N0N11RTMWHM/overview
- Store ID: 9N0N11RTMWHM
- Package name: DivyangChauhan.CooperativeLedger
- Publisher: CN=E262040C-30A8-40A4-800F-6C715C2EF7CF
- Publisher display name: Divyang Chauhan
- Package family: DivyangChauhan.CooperativeLedger_bmr436f27ets6

Partner Center says the reserved app must be submitted within three months. The public product URL is assigned but this does not mean the app is live.

## Build

The desktop project owns application version 1.0.2. Packaging derives 1.0.2.0, keeping the Store revision at zero. identity.json contains the values read from Partner Center. The 1.0.2 package adds both Excel import formats. Its local build does not establish submission or certification. The submission status above is historical and must be checked in Partner Center before upload.

```powershell
.\scripts\generate-brand-assets.ps1
.\scripts\build.ps1
.\scripts\test.ps1
.\scripts\package-msix.ps1
```

Build, test and package scripts accept -DotNet for a user-local SDK. Packaging also accepts -SdkBin and -IdentityPath. It requires the Windows SDK MakeAppx and MakePri tools. The default builds both x64 and x86, includes the .NET runtime, indexes scale-qualified logos and validates each package without skipping manifest validation. Every invocation uses a fresh staging directory. NuGet restores use checked-in lock files. Packages exclude development data, credentials, signing keys and debug symbols.

The output under artifacts/msix contains an unsigned .msixbundle, both unsigned .msix packages and SHA256.json. Submit the unsigned bundle when authorized. Microsoft signs Store packages. Sign a separate copy only for sideload testing, using a certificate already trusted on the test machine. Do not distribute development-signed builds as the Store release.

## Local verification

Use an isolated Windows user or VM for a full certification run. This development profile already contains a ledger. Do not run WACK launch tests against its default data folder.

The Windows UI driver can activate an installed package while passing an isolated synthetic data directory:

```powershell
$env:LEDGER_PACKAGE_AUMID = 'DivyangChauhan.CooperativeLedger_bmr436f27ets6!App'
dotnet run --project tests/CooperativeLedger.WindowsUi -c Release -- '<installed-path>/CooperativeLedger.Desktop.exe'
dotnet run --project tests/CooperativeLedger.WindowsUi -c Release -- '<installed-path>/CooperativeLedger.Desktop.exe' --store
dotnet run --project tests/CooperativeLedger.WindowsUi -c Release -- '<installed-path>/CooperativeLedger.Desktop.exe' --locations
Remove-Item Env:\LEDGER_PACKAGE_AUMID
```

The second command creates five Store screenshots and checks the bundled privacy text. It seeds a fresh synthetic database through application operations. It captures the rendered app with PrintWindow, without screenshot overlays. An unlocked desktop with at least 1366 by 768 app pixels is required. Evidence stays under artifacts/windows-ui-* until selected screenshots are copied to assets.

## Submission gates

- Privacy text is saved directly in Partner Center and bundled with the app for offline reading. The public GitHub Issues page is the support URL in the policy and listing.
- The owner selected free worldwide distribution. Category is Business. The completed questionnaire generated ESRB Everyone and PEGI 3+.
- Run the Windows App Certification Kit on the exact signed release candidate in an isolated Windows profile or VM. Inspect every failure and retain the XML/HTML report. MakeAppx validation is not WACK certification.
- Verify fresh installation without a preinstalled .NET runtime, package update with existing synthetic data, uninstall/reinstall retention of a chosen ledger folder, and restore from an external backup. Passing an application restart check does not establish package-upgrade behavior.
- Test the claimed Windows versions and architectures. This session uses Windows 11 Home Single Language x64, build 26300. Windows 10 and physical 32-bit Windows remain untested. The minimum package build is 19044; Microsoft's supported .NET/Windows combinations must also guide distribution.
- Complete keyboard-only, Narrator, high contrast and display-scaling checks before claiming accessibility support.
- The manifest declares only runFullTrust. Confirm acceptance during certification; packaging validation does not establish approval.
- Replace the rejected package with the verified 1.0.1.0 bundle when authorized. Update the saved privacy text, What's new and reviewer notes with the folder-selection workflow. Verify approval and public availability separately.

## Materials

listing.md has the proposed description, feature bullets, What's new and screenshot captions. certification-notes.md has reviewer steps and capability explanations. privacy.txt is the policy source embedded in the app. assets contains the Store icon and real app screenshots. licenses contains dependency notices and their provenance. [Verification](verification.md) records the local evidence and untested release scenarios.

## Microsoft references

Requirements were checked on 6 December 2026 against Microsoft's [Store readiness checklist](https://learn.microsoft.com/en-us/windows/apps/publish/store-readiness-checklist), [MSIX package requirements](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/app-package-requirements), [screenshot and logo requirements](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/screenshots-and-images), [file virtualization documentation](https://learn.microsoft.com/en-us/windows/msix/desktop/flexible-virtualization) and [.NET Windows support information](https://learn.microsoft.com/en-us/dotnet/core/install/windows).
