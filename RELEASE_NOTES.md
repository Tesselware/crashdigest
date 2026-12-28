# Release notes 0.2.0

## Added

- Composite scanner для Application Event Log и Windows Error Reporting.
- Профили анализа с периодами 1, 7 и 30 дней.
- Локальная история запусков и пользовательские настройки.
- Фильтры по severity, приложению и поисковому тексту.
- Review state, заметки и backup/restore с rollback.
- Горячие клавиши Ctrl+R, Ctrl+E, Ctrl+K и Escape.
- WER fixture integration test, backup/restore integration test и расширенный набор unit tests.
- Source breakdown на странице Scans.
- Portable ZIP и self-contained fallback installer EXE.

## Fixed

- Export command обновляет enabled-state после выбора incident.
- История сохраняет review state и заметки при повторном сканировании.
- Пустые и недоступные источники отображаются как понятные состояния.

## Known limitations

- Redaction чувствительных путей перед экспортом ещё не включён.
- Minidump, ETW и kernel dump не анализируются.
- Inno Setup compiler не входит в исходный репозиторий.
- DPI 125% и 200% требуют отдельной проверки на мониторе с таким системным масштабом.



