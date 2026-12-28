<p align="center">
  <img src="https://raw.githubusercontent.com/Tesselware/.github/main/assets/tesselware-mark.svg" width="72" alt="Tesselware" />
</p>
# Tesselware CrashDigest 0.2.0

Локальный desktop-анализатор сбоев Windows и приложений. CrashDigest объединяет Application Event Log и Windows Error Reporting, сохраняет историю, позволяет отметить инцидент проверенным, добавить заметку и экспортировать локальный Markdown-отчёт.

Продукт входит в линейку Tesselware Labs. Слоган бренда — «Open-source tools for a calmer Windows.»

## Возможности релиза

- WPF desktop UI на .NET 8 с Fluent-токенами Windows 11.
- Светлая и тёмная тема, русский интерфейс, клавиатурные сочетания Ctrl+R, Ctrl+E, Ctrl+K и Escape.
- Реальный Event Log scanner через `System.Diagnostics.Eventing.Reader`.
- Реальный WER scanner для стандартных `Report.wer` каталогов Windows.
- Профили «Быстрая проверка», «Неделя», «Только журнал» и «Глубокая проверка».
- Фильтры по severity, приложению и тексту evidence.
- Локальная история сканирований, review state и пользовательские заметки.
- Backup/restore для incidents, settings и scan history с rollback и undo.
- Markdown-экспорт выбранного инцидента через Save dialog.
- Прогресс по источникам, отмена, предупреждения доступа и устойчивые empty/error states.

Сканирование системных источников остаётся read-only. Write-flow относится к локальной истории, настройкам, заметкам и экспорту отчётов. Автоматическое исправление Windows не выполняется.

## Требования

- Windows 10 22H2 или Windows 11.
- .NET 8 Desktop Runtime для framework-dependent запуска.
- .NET 8 SDK для разработки и публикации.
- Inno Setup 6 только для сборки установщика.

WinUI 3 workload отсутствует в текущей среде, поэтому релиз собран на WPF. Контракты scanner/store изолированы от UI.

## Запуск

```powershell
dotnet restore .\CrashDigest.slnx
dotnet build .\CrashDigest.slnx
dotnet run --project .\src\CrashDigest\CrashDigest.csproj
```

## Проверка и публикация

```powershell
dotnet test .\CrashDigest.slnx --no-restore
pwsh -File .\scripts\publish.ps1
pwsh -File .\scripts\package.ps1
pwsh -File .\scripts\build-installer.ps1
```

Portable ZIP появится в `release/CrashDigest-0.2.0-win-x64-portable.zip`.

## Локальные данные

- Инциденты — `%LocalAppData%\Tesselware\CrashDigest\incidents.json`.
- Настройки профиля — `%LocalAppData%\Tesselware\CrashDigest\settings.json`.
- История запусков — `%LocalAppData%\Tesselware\CrashDigest\scan-history.json`.
- Сетевые запросы и telemetry отсутствуют.

Evidence может содержать локальные пути и имя пользователя. Проверьте отчёт перед передачей третьим лицам.

## Документы

- `docs/architecture.md` — техническая архитектура и Windows API.
- `docs/ux-ui.md` — интерфейс, состояния и доступность.
- `docs/threat-model.md` — угрозы и безопасные границы.
- `docs/visual-qa.md` — visual QA и ограничения DPI-проверки.
- `RELEASE_NOTES.md` — изменения версии 0.2.0.
- `PRIVACY.md` — локальные данные.
- `LICENSE` — MIT License.


