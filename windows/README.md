# Daylist Windows 2.1 (development candidate)
This is a native WPF desktop application targeting the Windows .NET Framework 4.8 runtime. It is a new implementation of the existing widget, not a repackaging of the prior quarantined executable. It directly manages the same local JSON database and GitHub sync records. It uses Windows DPAPI for the restricted private-repository token and does not start a local HTTP server or run PowerShell. Phone web files are unchanged.

Build on Windows with the .NET Framework 4.8 developer pack and a current Visual Studio/MSBuild installation:
```
dotnet build Daylist.csproj --configuration Release
```
The application accepts `--self-test` for a local isolated persistence test. The Inno Setup project is a conventional per-user installer definition, with a visible sign-in startup choice and standard uninstall. It retains the existing Data folder. It needs Inno Setup 6.3 or later.

**Do not use a release from this source until a normal Windows build, functional testing, and security scan have been performed.** No code signing certificate is configured. If any scanner issues a warning, do not override it. Do not restore the 2.0.1 binaries from quarantine. This is not a Microsoft-reviewed replacement.
