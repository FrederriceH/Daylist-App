# Daylist Windows 2.1 (development candidate)
This is a native WPF desktop application targeting the Windows .NET Framework 4.8 runtime. It is a new implementation of the existing widget, not a repackaging of the prior quarantined executable. It directly manages the same local JSON database and GitHub sync records. It uses Windows DPAPI for the restricted private-repository token and does not start a local HTTP server or run PowerShell. Phone web files are unchanged.

Build on Windows with the .NET Framework 4.8 developer pack and a current Visual Studio/MSBuild installation:
```
msbuild Daylist.csproj -restore -p:Configuration=Release
```
The application accepts `--self-test` for a local isolated persistence test. The Inno Setup project is a conventional per-user installer definition, with a visible sign-in startup choice and standard uninstall. It retains the existing Data folder. It needs Inno Setup 6.3 or later.

**Use only builds that have passed the Windows build, installer smoke test, and active antivirus checks.** No code signing certificate is configured. If any scanner issues a warning, do not override it. Do not restore the 2.0.1 binaries from quarantine. This is not a Microsoft-reviewed replacement.

The desktop widget is a borderless window hidden from the taskbar. Its tray menu can pin it above other windows. The ordinary default lets other windows cover the widget. A CI artifact explicitly named UNVERIFIED-TEST has not been scanned with active Defender; scan it before installation and do not run it if flagged. It is not a verified release.
