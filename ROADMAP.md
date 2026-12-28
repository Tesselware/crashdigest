# Roadmap

## Сейчас: релиз 0.2.0

- [x] WPF shell на .NET 8.
- [x] Fluent-like light/dark theme.
- [x] Навигация Overview, Incidents, Scans, Settings.
- [x] Event Log и WER scanner с локальной историей.
- [x] Прогресс, отмена и понятные предупреждения.
- [x] Локальная JSON history, профили, review state и заметки.
- [x] Unit tests и CI-заготовка.

## Следующая итерация: evidence и безопасный экспорт

- [ ] Добавить отдельную evidence timeline.
- [ ] Реализовать redaction путей, hostname и командной строки.
- [x] Экспорт Markdown выбранного инцидента через SaveFileDialog.
- [x] Поддержать WER reports из стандартных каталогов.

## После MVP: точность анализа

- [ ] Вынести правила в `IIncidentClassifier`.
- [ ] Добавить correlation повторных сбоев и confidence.
- [ ] Добавить minidump parser в read-only режиме.
- [ ] Добавить фильтры по severity, приложению и модулю.

## Release hardening

- [ ] Перейти на WinUI 3 после появления стабильного workload в среде или сохранить WPF после visual review.
- [ ] Подписывать установщик.
- [ ] Проверять обновления и целостность пакетов.
- [ ] Добавить SBOM и regression tests для локализации.





