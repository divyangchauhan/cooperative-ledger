# Release preparation verification

The 1.0.1 follow-up is recorded in [ledger folder verification](verification-1.0.1.md). The sections below retain the 6 December evidence for the rejected 1.0.0 submission. Work uses release/ms-store-preparation, based on c867f64. The original checkout's unrelated LoansPrototype and MembershipPrototype folders were preserved.

## Environment

Windows 11 Home Single Language x64, build 10.0.26300, at 200 percent display scaling. SDK 10.0.404 came from %LOCALAPPDATA%\CooperativeLedgerDev\dotnet. Windows SDK packaging tools were 10.0.26100.0. The packages contain .NET 10.0.15.

## Results

- Final Release solution build passed with zero warnings and errors. Log: artifacts/final-build.log.
- All 96 application tests and 54 WPF interaction/layout checks passed. Log: artifacts/final-tests.log.
- The installed x64 app passed 70 real Windows UI checks through IApplicationActivationManager. Coverage includes members, dues, monthly loans, local accounts, native backup/export dialogs, restore, restart, single-instance rejection and damaged-database recovery. Log: artifacts/packaged-ui.log. Evidence: artifacts/windows-ui-20261206-221902.
- The existing driver expected a status message and date no longer displayed by the dues workspace. It now verifies the selected member's ID and name. No financial expectations or application behavior changed to satisfy the test.
- The x86 package installed on this x64 host and passed the Store smoke workflow, opening members, dues, a monthly loan, savings, backup/export and offline privacy. Evidence: artifacts/windows-ui-20261206-222118. This was not a physical 32-bit Windows test or the full 70-check suite.
- The previous x64 candidate installed after the initial privacy correction. The installed CooperativeLedger.Desktop.dll hash matched the staging copy. The Store smoke workflow passed, including embedded privacy. Evidence: artifacts/windows-ui-20261206-222338. Log: artifacts/final-installed-smoke.log. The 70-check run preceded the privacy wording, license files and scaled-logo adjustments.
- After the repository became public, the policy and Store listing draft gained its public Issues support URL. Both architectures were rebuilt and passed MakePri and MakeAppx validation. Their staged desktop assemblies contain the complete updated policy text. Log: artifacts/public-support-package.log. This text-only rebuild has not been installed or rerun through Windows UI checks.
- Five final screenshots show the installed app with synthetic Sample Housing Society records. Each is a 3000 by 1735 PNG client-area capture under 1 MB. They are in assets. The Store icon and package logos were generated from Assets/Logo.xaml. The 125 percent Store logo is 63 by 63 pixels.
- MakePri indexing and MakeAppx package and bundle validation passed for x64 and x86. Package identity matches Partner Center.
- The NuGet audit reported no known vulnerable direct or transitive desktop dependencies using the configured sources at the time of the check.
- All app interaction used isolated synthetic data. Removing test packages and installing the final candidate left the existing default ledger file's hash unchanged. Its write time remained 4 December 2026. No real records were opened or used in screenshots.

## Candidate

Unsigned bundle: artifacts/msix/20261206-223809-848be8/CooperativeLedger-1.0.0.0.msixbundle.

SHA-256: 49202032937CEB21D9F1147AD4A6A4109B71876A3610ED3F4887C61E2EE56B6A.

The same folder contains both architecture packages and SHA256.json. The signed test copy under artifacts/install-test and the installed x64 package are from the previous candidate, before the public support URL was added. No test process remains running.

## Microsoft Store submission

Submitted on 6 December 2026 through the T3 browser. Submission 1, ID 1152921505702616375, under product 9N0N11RTMWHM entered certification that day. The 7 December report failed policy 10.6.3 for unvirtualizedResources and requested more capability justification with a valid support or developer URL. The owner chose user-selected storage instead. No replacement has been submitted, and public availability has not been established.

- The owner selected free distribution worldwide. All worldwide markets, public discoverability and automatic publication after certification were saved.
- Uploaded the exact unsigned candidate listed above. Partner Center marked the package Validated and Packages Complete.
- Saved Business as the category and declared that the app accesses personal information. Saved the complete bundled policy through Partner Center's privacy policy text option. A separately hosted privacy URL is not required for this submission.
- Saved https://github.com/divyangchauhan/cooperative-ledger/issues as the support URL and the public repository as the website.
- Saved the English United States description, short description, six features, five desktop screenshots with captions and the 300-pixel app icon. Reopened the listing and confirmed that the text, five screenshot entries and their captions persisted.
- Completed the IARC questionnaire for All Other App Types, with no ratings-relevant downloaded content, native social sharing, online content, age-restricted products, location sharing, purchases, cash or digital-asset rewards, browser/search functionality, or primary news/education purpose. Generated ratings include ESRB Everyone, IARC 3+ and PEGI 3+.
- Saved the unvirtualizedResources justification and first-run reviewer instructions under Additional Testing Information. The upload warning requires Microsoft's approval for that capability; no approval is claimed.
- All six submission sections showed Complete before submission. After Submit for certification, the optional feedback form was dismissed and the overview confirmed In certification.

The Store submission did not publish source commits to GitHub. On 8 December the owner requested implementation of folder selection and a PR including the release preparation.

## Remaining validation limits

WACK could not run. Starting appcert.exe with redirected output returned "The requested operation requires elevation." No WACK pass is claimed. Run the signed candidate from an elevated session in an isolated Windows profile or VM so automatic launch tests cannot open an operator's ledger.

Clean-machine installation without developer prerequisites, package upgrade, default-folder writes and uninstall/reinstall with a synthetic ledger in an isolated profile, Windows 10, native 32-bit Windows, Narrator, high contrast and a full keyboard-only workflow remain untested. Existing-data hash preservation here does not establish those scenarios.

Certification failed for this candidate. See the 1.0.1 follow-up for current package behavior and validation limits. README.md links the validation checklist and Microsoft references.
