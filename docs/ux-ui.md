# UX/UI plan 0.2.0

## Core screens

Overview показывает summary, metrics, search, последние incidents и detail pane. Incidents добавляет search, severity filter, application filter и reset. Scans показывает progress, source breakdown и историю запусков. Settings показывает profiles, WER toggle, history, hotkeys и локальные пути.

## States

- first run without history
- scanning by source with progress
- WER unavailable or denied
- empty event log
- duplicate incident correlation
- reviewed incident with note
- long evidence and local path truncation
- export success or save error
- corrupted settings or history file
- light/dark theme

## Keyboard

Ctrl+R запускает scan. Ctrl+E открывает export selected incident. Ctrl+K переводит фокус в search. Escape отменяет текущий scan. Tab проходит по title bar, rail, filters, list и detail controls.

## Accessibility

Severity сопровождается текстом и glyph. Focus остаётся видимым в light/dark themes. Search and filter controls имеют accessibility IDs. Review checkbox, note field и save command представлены в AX tree.

## Responsive desktop layout

Окно поддерживает 1000×660 как минимальный размер. При compact width основная колонка сохраняет вертикальную прокрутку. Mobile layout не является целью WPF desktop продукта.

## Privacy copy

Settings явно показывает локальный storage path. Export остаётся на выбранном пользователем диске. Evidence может содержать пути Windows, поэтому перед передачей отчёта нужен ручной review.
