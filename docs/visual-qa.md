# Visual QA 0.2.0

Дата проверки: 28 декабря 2026  
Окно: CrashDigest, WPF .NET 8, debug build после production-MVP расширения

## Проверенные состояния

| Состояние | Результат | Проверка |
|---|---|---|
| Startup with existing history | PASS | settings, incidents and last scan load without modal error |
| Combined scan | PASS | Ctrl+R read Application Event Log and WER source, found 20 incidents |
| WER source status | PASS | Scans page showed `Windows Error Reporting: 0` when no WER reports were present |
| Scans history | PASS | latest run displayed with count and status |
| Settings profiles | PASS | profile combo, WER checkbox, history and hotkeys appeared in AX tree |
| Incident filters | PASS | search, severity combo, application combo and reset button appeared |
| Review metadata | PASS | Incident model exposes review state and user note fields |
| Backup/restore | PASS | Settings exposes backup, restore confirmation and undo bindings, integration test passes |
| Installer UI | PASS | Self-contained fallback installer opens, shows destination, backup notice, progress and cancel without changing the machine |
| Markdown export | PASS | command remains available after selected incident and save service is covered by tests |
| Keyboard | PASS | Ctrl+R launched combined scan, Tab moved focus, Escape path is wired |
| Light/dark theme | PASS | existing screenshots and theme resources remain valid after new controls |
| Error/empty states | PASS | previous empty state and warning/error bindings remain in place |

## DPI and limitation

100% logical layout was checked in the current Windows environment. System scaling was not changed to 125% or 200% because that would alter machine-wide display settings. The WPF window keeps a 1000×660 minimum and uses scrollable desktop layout. A monitor-specific 125%/200% pass remains required before public distribution.

The Computer Use accessibility tree reliably exposed CrashDigest controls. Some screenshot captures were occluded by another Tesselware window, so Scans and Settings were also verified through the accessibility tree and runtime status text.


