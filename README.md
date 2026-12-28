# Tesselware CrashDigest 0.1.0
[Product page](https://tesselware.github.io/site/apps/crashdigest/) · [Latest release](https://github.com/Tesselware/crashdigest/releases/latest) · [Actions](https://github.com/Tesselware/crashdigest/actions)


Премиальный локальный анализатор сбоев Windows и приложений. CrashDigest читает журнал `Application`, группирует события 1000/1001 и показывает пользователю короткое объяснение, faulting module и evidence.

Продукт входит в временную линейку Tesselware Labs. Брендовый слоган — «Open-source tools for a calmer Windows.»

## Что работает в MVP

- Нативное WPF-приложение на .NET 8.
- Fluent-like оболочка Windows 11 с русским интерфейсом.
- Светлая и тёмная тема.
- Read-only сканирование локального журнала Application за выбранный период 1, 7 или 30 дней.
- Список инцидентов, поиск, detail pane и рабочая навигация.
- Markdown-экспорт выбранного инцидента через Save dialog.
- Прогресс, отмена, предупреждение о доступе и безопасная обработка пустого журнала.
- Локальная история в `%LocalAppData%\Tesselware\CrashDigest\incidents.json`.
- Portable ZIP и исходник Inno Setup installer.

## Требования

- Windows 10 22H2 или Windows 11.
- .NET 8 Desktop Runtime для framework-dependent запуска.
- .NET 8 SDK для разработки и публикации.
- Inno Setup 6 только для сборки `.exe` установщика.

WinUI 3 workload в среде отсутствует, поэтому MVP собран на WPF. UI-решения и границы сервисов оставлены так, чтобы позднее вынести представление в WinUI без замены scanner/store контрактов.

## Запуск

```powershell
dotnet restore .\CrashDigest.slnx
dotnet build .\CrashDigest.slnx
dotnet run --project .\src\CrashDigest\CrashDigest.csproj
```

## Проверка

```powershell
dotnet test .\CrashDigest.slnx --no-restore
```

## Публикация

```powershell
pwsh -File .\scripts\publish.ps1
pwsh -File .\scripts\package.ps1
pwsh -File .\scripts\build-installer.ps1
```

Portable ZIP появится в `release/CrashDigest-0.1.0-win-x64-portable.zip`. Подробности находятся в [`installer/README.md`](installer/README.md) и [`release/README.md`](release/README.md).

## Документы

- `src/CrashDigest` — приложение и сервисы.
- `tests/CrashDigest.Tests` — MSTest.
- `docs/architecture.md` — техническая архитектура.
- `docs/ux-ui.md` — UX/UI и визуальные состояния.
- `docs/threat-model.md` — угрозы и безопасные границы.
- `docs/visual-qa.md` — фактически выполненная visual QA.
- `ROADMAP.md` — порядок следующих итераций.
- `PRIVACY.md` — локальные данные и ограничения приватности.
- `LICENSE` — MIT License.

## Безопасность

MVP работает с `asInvoker`, не запускает shell-команды, не меняет службы, реестр, журналы или dump-файлы и не отправляет telemetry. Сканирование читает локальный Event Log. Перед публикацией отчёта проверьте evidence, так как redaction чувствительных путей пока не включён.

