# WorkTimeTracker

A lightweight, self-contained Windows system tray utility (WPF / .NET Framework 4.8) for tracking daily work hours, automatic break deductions, progress thresholds, overtime, and workday history.

## Features

- **System Tray Progress Indicator:** Dynamically colors the tray icon based on configurable progress thresholds and blinks when the daily work target reaches 100%.
- **Automatic Session Detection:** Tracks Windows lock/unlock and logoff events to prompt closing yesterday's active workday and starting a new day on first daily logon.
- **Break Deductions & Overnight Shifts:** Supports multiple configurable breaks with smooth partial-break elapsed tracking, overlapping break merging, and shifts crossing midnight.
- **Workday History:** View, edit, add, delete, export, and import historical workdays with snapshotted break and target work durations so later settings changes do not alter past records.
- **Portable by Design:** Stores all settings and history in a single human-readable, locale-independent `WorkTimeTracker.xml` file in the same directory as `WorkTimeTracker.exe` (no `%AppData%` or registry dependency).
- **Single-Instance Guard:** Prevents launching duplicate tray instances via a session-local named mutex.

## Usage

- **Left-click tray icon:** Open or toggle the worktime statistics popup (elapsed time, remaining time or overtime, start/end times, progress bar, and quick start/modify/end links).
- **Right-click tray icon:** Access **Settings**, **History**, or **Exit**.

## Project Structure

- `App.xaml` / `App.xaml.cs` — Application lifecycle, single-instance mutex, tray/session initialization and cleanup.
- `WindowManager.cs` — Single-instance window coordination and multi-monitor/DPI-aware popup positioning.
- `Config.cs` / `UserData.cs` — Portable atomic XML storage (`WorkTimeTracker.xml`), batched saves, cached sorted collections, and XML import/export.
- `WorkdayHandler.cs` — Workday start/end logic, merged break overlap calculations, and progress percentage math.
- `SessionHandler.cs` — Windows `SystemEvents` lock/unlock/logoff listener.
- `ui_NotifyIcon.cs` / `Helper.cs` — Tray icon rendering and duration formatting helpers.
- `Models/` — Observable domain models (`Break`, `Colour`, `Day`, `Subtitle`, `Threshold`).
- `wnd_*.xaml` — WPF views for Notification popup, Settings, History, Workday Automation, Start/Modify, and End dialogs.

## Building

Requires Visual Studio / MSBuild with the **.NET Framework 4.8** targeting pack.

```powershell
msbuild WorkTimeTracker.sln /t:Rebuild /p:Configuration=Release
```

The portable executable and its dependencies are written to `WorkTimeTracker\bin\Release\`.

