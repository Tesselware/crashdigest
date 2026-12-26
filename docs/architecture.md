# Техническая архитектура

Статус: MVP 0.1  
Продукт: Tesselware CrashDigest  
Бренд: Tesselware Labs  
Слоган: Open-source tools for a calmer Windows.

## Решение для среды

WinUI 3 workload в текущей среде не установлен. Для runnable MVP выбран WPF на .NET 8. Интерфейс использует собственные Fluent-токены, Segoe UI Variable, Windows 11 spacing, лёгкие поверхности и поддержку светлой/тёмной темы. Такой fallback сохраняет нативный Windows desktop UI и не требует установки workload или внешнего UI-пакета.

## Слои

```text
WPF window and XAML views
    ↓ data binding
MainViewModel and commands
    ↓ typed interfaces
IIncidentScanner / IIncidentStore
    ↓
WindowsEventLogScanner / LocalIncidentStore
    ↓
Windows Event Log API / %LocalAppData% JSON
```

- UI не вызывает системные API напрямую.
- ViewModel управляет состояниями загрузки, отмены, ошибок, поиска и навигации.
- Сервис сканирования выполняет только чтение журнала `Application`.
- Локальное хранилище сохраняет максимум 500 нормализованных инцидентов в JSON под профилем текущего пользователя.

## Windows API и источники MVP

`System.Diagnostics.Eventing.Reader` используется через `EventLogQuery` и `EventLogReader` для событий 1000 и 1001 за последние семь дней. Эти события покрывают Application Error и Windows Error Reporting. `EventRecord.FormatDescription()` используется для локализованного текста доказательства, а регулярные выражения извлекают приложение, faulting module и exception code на английском и русском шаблонах.

Сканирование запускается без elevation. Если журнал недоступен, приложение показывает понятное предупреждение и не меняет политики доступа.

## Модули

- `Models/Incident.cs` — нормализованная запись инцидента и UI-метки.
- `Models/ScanResult.cs` — результат и прогресс сканирования.
- `Services/WindowsEventLogScanner.cs` — read-only collector, дедупликация и ограничение evidence.
- `Services/LocalIncidentStore.cs` — локальное JSON-хранилище.
- `Services/IncidentReportExporter.cs` — локальный Markdown-экспорт выбранного incident.
- `ViewModels/MainViewModel.cs` — состояние экрана и команды.
- `Themes/LightTheme.xaml`, `Themes/DarkTheme.xaml` — Fluent-like tokens и контролы.
- `MainWindow.xaml` — оболочка, overview, список инцидентов и детали.

## Модель данных

`Incident` содержит `Id`, `OccurredAt`, `ApplicationName`, `ProcessName`, `EventId`, `FaultingModule`, `Severity`, `Summary`, `Source`, `ErrorCode` и короткий `Evidence`. ID вычисляется как SHA-256 от даты, приложения, события и модуля, поэтому повторное чтение одного события не создаёт дубликат.

История MVP хранится в `%LocalAppData%\Tesselware\CrashDigest\incidents.json`. В файле нет произвольных команд и он не используется для запуска процессов.

## Ограничения MVP

- Поддерживается только журнал `Application` и события 1000/1001.
- Анализ minidump, ETW и kernel dump пока не реализован.
- Markdown-экспорт выбранного инцидента доступен через Save dialog. JSON и redaction остаются следующим шагом.
- Парсер описаний рассчитан на стандартные англоязычные и русские поля событий. Неизвестный формат сохраняется в evidence без попытки догадки.
- На тестовом компьютере результат зависит от наличия событий в журнале. Пустой журнал считается корректным состоянием.

## Дальнейший план

1. Добавить WER reports и безопасный redaction перед экспортом.
2. Вынести правила классификации в отдельный `IIncidentClassifier`.
3. Добавить поддержку minidump через отдельный read-only parser.
4. Подключить автообновление и подпись установщика после стабилизации модели данных.


