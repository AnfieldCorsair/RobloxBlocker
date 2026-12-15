# Roblox Blocker

**Application language: English.** [Русская версия](README.ru.md) · [Home](README.md)

Roblox Blocker is a Windows utility that helps restrict Roblox processes. Its UI is built with Avalonia 12.2, defaults to English, and can be switched to Russian. Light and dark themes are available; both preferences are saved. The enforcement features rely on Windows APIs, so the current build targets Windows. It can terminate selected processes, block their network access through Windows Firewall, and prevent launch by using Image File Execution Options (IFEO).

## Features

Each target can use one or more of these independently configurable protection levels:

1. **Terminate process** — detects and terminates selected processes.
2. **Block network access** — creates a Windows Defender Firewall rule for the executable.
3. **Block launch** — uses Image File Execution Options (IFEO).

The default targets are `RobloxPlayerBeta.exe`, `RobloxPlayerLauncher.exe`, `RobloxStudioBeta.exe`, and `RobloxStudioLauncherBeta.exe`. Targets can be edited in the main window; the process tree helps find child processes.

The app also provides a settings password, Task Scheduler startup, an event log, and a system-tray status icon. Closing or minimizing the window hides it to the tray; reopen it from the tray icon menu. **Restore all rules** disables protection and removes Roblox Blocker-managed Firewall and IFEO entries for all recorded targets while preserving the target list and password. The activity log includes timings for process scans, rule synchronization, process-tree refreshes, startup changes, and rule restoration.

## Requirements

- Windows 10 or 11.
- .NET 10 for Windows when using a framework-dependent build. A self-contained publish includes the runtime.
- Administrator privileges are required for firewall and IFEO operations. The app requests elevation at startup.

## Build

Install the .NET 10 SDK, then run these commands from the project directory:

```powershell
dotnet restore
dotnet build -c Release
```

To publish a self-contained build for 64-bit Windows:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

The output is in `bin/Release/net10.0-windows/win-x64/publish/`. Replace `win-x64` with the appropriate RID for another architecture, such as `win-arm64`.

## First run

1. Launch `RobloxBlocker.exe` and approve the UAC prompt.
2. On first open, set a settings password (at least 6 characters). If you decline, the app continues without password protection for its settings window.
3. Select the target processes and enable the protection levels you need.
4. Enable the startup option in the window to launch at sign-in. Creating the scheduled task requires elevation.

The `--tray` argument starts the app with its main window hidden and its system-tray icon visible.

## Data and limitations

- Settings are stored in `%ProgramData%\RobloxBlocker\config.json`. The password is stored as a salted PBKDF2-SHA256 hash, never as plain text. Password writes use a temporary file and are read back for verification. If an older file exists at `%AppData%\RobloxBlocker\config.json`, the app migrates the settings to the new location.
- Process termination works only while the app is running. Firewall and IFEO rules may remain active after the app exits; on the next start, the app synchronizes them with the saved settings. To remove rules, disable the relevant levels and keep the app running until synchronization completes.
- This is not a guaranteed restriction or a replacement for Windows parental controls. A computer administrator can change system settings, remove the app, or bypass its restrictions.
- The password gates access to the settings window within the app; it is not a security boundary against an administrator.
- Firewall and IFEO rules affect the system. Verify the selected process names and understand the impact before enabling them.

## License

This project is licensed under the **GNU Affero General Public License v3.0 (AGPL-3.0)**. See [`LICENSE`](LICENSE) for the full text.
