Third-party software included with Cooperative Ledger 1.0.1

packages.json lists the resolved NuGet dependency versions and license declarations. sources.json records where the included license texts came from. These notices apply to their respective dependencies, not to Cooperative Ledger itself.

ClosedXML 0.105.1: ClosedXML-LICENSE.txt
ClosedXML.Parser 2.0.0: ClosedXML.Parser-LICENSE.txt
DocumentFormat.OpenXml and DocumentFormat.OpenXml.Framework 3.1.1: OpenXML-LICENSE.txt
ExcelNumberFormat 1.1.0: ExcelNumberFormat-LICENSE.txt
RBush.Signed 4.0.0: RBush-LICENSE.txt
SixLabors.Fonts 1.0.0: Fonts-LICENSE.txt
SQLitePCLRaw packages 2.1.13: SQLitePCLRaw-LICENSE.txt and SQLitePCLRaw-NOTICE.txt
Microsoft.Data.Sqlite packages 10.0.15: dotnet-LICENSE.txt
.NET runtime 10.0.15: dotnet-LICENSE.txt and dotnet-THIRD-PARTY-NOTICES.txt
.NET Windows Desktop runtime 10.0.15: windowsdesktop-LICENSE.txt

SQLitePCLRaw 2.1.13 declares Apache-2.0 in NuGet metadata but provides no source commit and has no upstream v2.1.13 tag. The license and notices here are retained from the preceding v2.1.12 tag. Its notices cover optional SQLite providers; this app uses e_sqlite3, not SQLCipher. Review this source mapping when updating the dependency.

Microsoft runtime notices were copied from the installed NuGet runtime packages. Recheck versions and refresh notices when updating .NET or any dependency. Keep the original license and notice text unchanged.
