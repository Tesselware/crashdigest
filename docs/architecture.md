# CrashDigest architecture 0.2.0

## Runtime stack

WinUI 3 workload недоступен в текущей среде, поэтому desktop UI собран на WPF .NET 8. Fluent-токены, Segoe UI Variable, Windows 11 spacing и light/dark resources остаются в XAML. Системные источники изолированы за typed interfaces.

```text
WPF/XAML
  ↓ bindings + commands
MainViewModel
  ↓
CompositeIncidentScanner ── WindowsEventLogScanner ── EventLogReader
                         └─ WerReportScanner ───────── Report.wer files
  ↓
LocalIncidentStore + LocalUserSettingsStore
  ↓
%LocalAppData%\Tesselware\CrashDigest
```

## Collectors

`WindowsEventLogScanner` читает журнал `Application` через `EventLogQuery` и события 1000/1001. `WerReportScanner` читает `Report.wer` из локальных стандартных каталогов `ReportArchive` и `ReportQueue`. Оба collector работают без elevation и не изменяют источники.

`CompositeIncidentScanner` объединяет результаты, дедуплицирует incident IDs, возвращает source breakdown и прогресс по источникам. WER можно отключить в профиле «Только журнал».

## Local persistence

- `incidents.json` хранит до 500 нормализованных инцидентов, включая `IsReviewed` и `UserNote`.
- `LocalBackupService` создаёт zip backup трёх JSON-файлов, делает rollback перед restore и поддерживает undo.
- `settings.json` хранит выбранный профиль, период, включение WER, историю и hotkeys.
- `scan-history.json` хранит до 50 запусков с датой, scope, числом событий и статусом.
- JSON-файлы не используются как источник команд и не запускают процессы.

## User flows

1. Overview запускает Ctrl+R или кнопку сканирования.
2. Composite scanner читает Event Log и, если включено, WER.
3. Пользователь фильтрует incidents по приложению, severity и тексту.
4. Выбранный incident можно пометить проверенным, сохранить заметку и экспортировать Markdown.
5. Scans показывает source breakdown и историю запусков.
6. Settings меняет профиль, WER, history и hotkeys. Настройки сохраняются локально.

## Safety boundaries

Сканирование, чтение WER и просмотр evidence read-only. Write-flow ограничен локальными JSON, заметками и выбранным пользователем экспортом. Приложение не изменяет реестр, службы, Event Log, dump-файлы или права доступа. Поддержка minidump, ETW и auto-remediation остаётся отдельными будущими модулями.

