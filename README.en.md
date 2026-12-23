# Roblox Blocker

[Русская версия](README.ru.md) · [Home](README.md) · [Changelog (in Russian)](CHANGELOG.md)

Roblox Blocker is a Windows app that restricts Roblox processes: it terminates them, blocks their network access through Windows Firewall, and prevents launch through Image File Execution Options (IFEO). The interface is built with Avalonia 12.2. It defaults to English and can be switched to Russian; light and dark themes are available. Language and theme choices are saved.

## Features

Three levels can be enabled independently for each process in the list:

| Level | How it works | When it is applied |
|---|---|---|
| **Terminate** | Finds the process by name and terminates it | Every second while the app is running |
| **Network** | Creates two blocking Windows Defender Firewall rules for the executable: inbound and outbound | When settings change, when a new path is found, and every 30 seconds |
| **Block launch** | Assigns a stub debugger to the executable in IFEO, so it does not start from any folder | When settings change and every 30 seconds |

Protection is on by default, and the list contains `RobloxPlayerBeta.exe`, `RobloxPlayerLauncher.exe`, `RobloxStudioBeta.exe`, and `RobloxStudioLauncherBeta.exe`. These and any processes you add start with only the Terminate level enabled.

The app also provides:

- **Target list.** Add a process by name or check it in the tree of child processes. System processes (`explorer`, `svchost`, `lsass`, and others) and Roblox Blocker itself cannot be added.
- **Restore all rules.** The button turns protection off and removes every Firewall and IFEO rule created by the app. The target list and password are kept. A rule that Windows refuses to remove stays on record for another cleanup attempt.
- **Settings password.** Requested when the window is first opened after launch, on exit, and when changing the password.
- **Startup.** A Task Scheduler task starts the app 15 seconds after the user signs in, with highest privileges and no UAC prompt.
- **System tray.** Closing or minimizing the window hides it to the tray. Click the icon or use its menu to reopen it. The icon's tooltip shows the protection state.
- **Activity log.** Keeps the last 300 lines of the current session, including timings for process scans, rule synchronization, tree refreshes, startup changes, window hiding, and rule restoration. Most log entries are in English regardless of the interface language.

## Requirements

- Windows 10 or 11.
- Administrator privileges: the app requests them through UAC at startup.
- The .NET 10 runtime for a regular (framework-dependent) build. A self-contained publish already includes it.

## Build

The .NET 10 SDK is required. Run these commands from the project directory:

```powershell
dotnet restore
dotnet build -c Release
```

To publish a self-contained build for 64-bit Windows:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

The output is in `bin/Release/net10.0-windows/win-x64/publish/`. Avalonia's native libraries are placed next to `RobloxBlocker.exe`, so move the whole folder together. For another architecture, replace `win-x64` with the matching RID, such as `win-arm64`.

## First run

1. Launch `RobloxBlocker.exe` and approve the UAC prompt.
2. Set a settings password of at least 6 characters. If you decline, the settings window stays without a password; you can set one later with **Change password**.
3. Choose a language and theme.
4. Enable the levels you need for the processes in the list.
5. To launch at sign-in, enable **Start with Windows**.

With the `--tray` argument, the app starts hidden with its icon in the tray. Only one copy runs per user session.

## Removing the app

1. Click **Restore all rules** and wait for the `Restore completed` entry in the log.
2. Turn off **Start with Windows** to delete the scheduled task.
3. Exit from the tray icon menu.
4. Delete the app folder and `%ProgramData%\RobloxBlocker`.

## Data

- Settings are stored in `%ProgramData%\RobloxBlocker\config.json`. The file is written atomically through a temporary file.
- A salted PBKDF2-SHA256 hash is stored instead of the password. After a password is saved, the file is read back and the hash is compared.
- If that file does not exist but `%AppData%\RobloxBlocker\config.json` from an earlier version does, the settings are moved to the new location.
- If the settings file is damaged, the app creates a new one with default values and no password.

## Limitations

- Processes are terminated only while the app is running. Firewall and IFEO rules stay active after exit; on the next start, the app brings them in line with the settings. Turning off protection, disabling a level, or removing a process from the list removes the related rules.
- For the Network level, executables are searched for in the `Roblox` folders under `%LocalAppData%`, `Program Files`, and `Program Files (x86)`. A copy elsewhere is blocked after its first launch, once its path is known. `%LocalAppData%` belongs to the account the app runs under.
- IFEO works by file name and affects every program with that name. If another debugger is already assigned to the executable, the app leaves it in place and reports this in the log.
- The app does not replace Windows parental controls. A computer administrator can change settings, remove the app, or bypass its restrictions; the password does not protect against an administrator.

## License

Copyright © 2026 AnfieldCorsair. [MIT + NO CLAUDE License (MITNC-1.0)](LICENSE), SPDX: `LicenseRef-MITNC-1.0`. Original text: [the-shop/mitnc](https://github.com/the-shop/mitnc).

- **For everyone except Anthropic.** The code may be used, modified, distributed, and sold under MIT-style terms.
- **NO CLAUDE.** Section 2 grants no rights to Anthropic, PBC, its affiliates, those acting on their behalf, or their crawlers, models, and services: no use, no training, no data collection. Copies and derivative works must keep this exclusion.
- **Your choice of tools.** Independent users may work with the code in any tools for their own purposes.
- **Source-available.** This is not open source as defined by the OSI.

The license applies from the version that introduced it onward. Versions 1.1 through 2.1, up to and including commit [`261fa50`](https://github.com/AnfieldCorsair/RobloxBlocker/tree/261fa50f9369c337ddcf7af9db91a59a12f229fa), were published under AGPL-3.0-only and remain available under it.

Avalonia, System.Management, and other dependencies are distributed under their own licenses. The [`LICENSE`](LICENSE) file is authoritative; this is only a summary.

[MITNC Pulse](https://mitncpulse.dev/#repo/AnfieldCorsair/RobloxBlocker) tracks projects under this license. The [`declauded`](https://github.com/delip/declauded) badge means that the project's license excludes Anthropic.
