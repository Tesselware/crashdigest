using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Data;
using System.Windows.Input;
using Tesselware.CrashDigest.Models;
using Tesselware.CrashDigest.Services;

namespace Tesselware.CrashDigest.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged
{
    private readonly IIncidentScanner _scanner;
    private readonly IIncidentStore _store;
    private readonly IUserSettingsStore? _settingsStore;
    private readonly CompositeIncidentScanner? _compositeScanner;
    private readonly LocalBackupService? _backupService;
    private readonly CancellationTokenSource _lifetime = new();
    private CancellationTokenSource? _scanCancellation;
    private Incident? _selectedIncident;
    private string _searchText = string.Empty;
    private string _currentView = "Обзор";
    private string _severityFilter = "Все";
    private string _applicationFilter = "Все приложения";
    private string _selectedProfileName = "Неделя";
    private bool _isScanning;
    private bool _isDarkTheme;
    private bool _keepHistory = true;
    private bool _includeWer = true;
    private bool _hotkeysEnabled = true;
    private bool _isSelectedIncidentReviewed;
    private string _selectedIncidentNote = string.Empty;
    private int _scanPeriodDays = 7;
    private int _progressValue;
    private string _progressMessage = "Готово к сканированию";
    private string _statusText = "История сканирования пока пуста";
    private string _lastScanLabel = "Ещё не запускалось";
    private string _sourcesSummary = "Источники ещё не проверялись";
    private string? _warningMessage;
    private string? _errorMessage;
    private bool _loadingSettings;
    private string? _lastRollbackPath;

    public MainViewModel(
        IIncidentScanner scanner,
        IIncidentStore store,
        IUserSettingsStore? settingsStore = null,
        CompositeIncidentScanner? compositeScanner = null,
        LocalBackupService? backupService = null)
    {
        _scanner = scanner;
        _store = store;
        _settingsStore = settingsStore;
        _compositeScanner = compositeScanner;
        _backupService = backupService;
        Incidents = new ObservableCollection<Incident>();
        ScanHistory = new ObservableCollection<ScanHistoryEntry>();
        Profiles = new ObservableCollection<ScanProfile>
        {
            new("Быстрая проверка", 1, true, true),
            new("Неделя", 7, true, true),
            new("Только журнал", 7, false, true),
            new("Глубокая проверка", 30, true, true)
        };
        ScanPeriodOptions = new ObservableCollection<int> { 1, 7, 30 };
        SeverityOptions = new ObservableCollection<string> { "Все", "Критичные", "Предупреждения", "Информация" };
        ApplicationOptions = new ObservableCollection<string> { "Все приложения" };
        IncidentsView = CollectionViewSource.GetDefaultView(Incidents);
        IncidentsView.Filter = FilterIncident;
        ScanCommand = new AsyncRelayCommand(ScanAsync, () => !IsScanning);
        CancelScanCommand = new RelayCommand(CancelScan, () => IsScanning);
        ClearSearchCommand = new RelayCommand(() => SearchText = string.Empty);
        ResetFiltersCommand = new RelayCommand(ResetFilters);
        ExportCommand = new RelayCommand(RequestExport, () => HasSelectedIncident);
        SaveIncidentCommand = new AsyncRelayCommand(SaveSelectedIncidentAsync, () => HasSelectedIncident);
        BackupCommand = new RelayCommand(() => BackupRequested?.Invoke(this, EventArgs.Empty), () => _backupService is not null);
        RestoreCommand = new RelayCommand(() => RestoreRequested?.Invoke(this, EventArgs.Empty), () => _backupService is not null);
        UndoRestoreCommand = new AsyncRelayCommand(UndoRestoreAsync, () => !string.IsNullOrWhiteSpace(_lastRollbackPath));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler? ExportRequested;
    public event EventHandler? BackupRequested;
    public event EventHandler? RestoreRequested;

    public ObservableCollection<Incident> Incidents { get; }
    public ObservableCollection<ScanHistoryEntry> ScanHistory { get; }
    public ObservableCollection<ScanProfile> Profiles { get; }
    public ObservableCollection<int> ScanPeriodOptions { get; }
    public ObservableCollection<string> SeverityOptions { get; }
    public ObservableCollection<string> ApplicationOptions { get; }
    public ICollectionView IncidentsView { get; }
    public ICommand ScanCommand { get; }
    public ICommand CancelScanCommand { get; }
    public ICommand ClearSearchCommand { get; }
    public ICommand ResetFiltersCommand { get; }
    public ICommand ExportCommand { get; }
    public ICommand SaveIncidentCommand { get; }
    public ICommand BackupCommand { get; }
    public ICommand RestoreCommand { get; }
    public ICommand UndoRestoreCommand { get; }

    public Incident? SelectedIncident
    {
        get => _selectedIncident;
        set
        {
            if (SetProperty(ref _selectedIncident, value))
            {
                _isSelectedIncidentReviewed = value?.IsReviewed ?? false;
                _selectedIncidentNote = value?.UserNote ?? string.Empty;
                OnPropertyChanged(nameof(HasSelectedIncident));
                OnPropertyChanged(nameof(IsSelectedIncidentReviewed));
                OnPropertyChanged(nameof(SelectedIncidentNote));
                OnPropertyChanged(nameof(SelectedIncidentReviewLabel));
                RaiseCommandCanExecuteChanged();
            }
        }
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                IncidentsView.Refresh();
                OnPropertyChanged(nameof(VisibleIncidentCount));
            }
        }
    }

    public string SeverityFilter
    {
        get => _severityFilter;
        set
        {
            if (SetProperty(ref _severityFilter, value))
            {
                IncidentsView.Refresh();
                OnPropertyChanged(nameof(VisibleIncidentCount));
            }
        }
    }

    public string ApplicationFilter
    {
        get => _applicationFilter;
        set
        {
            if (SetProperty(ref _applicationFilter, value))
            {
                IncidentsView.Refresh();
                OnPropertyChanged(nameof(VisibleIncidentCount));
            }
        }
    }

    public string CurrentView
    {
        get => _currentView;
        set
        {
            if (SetProperty(ref _currentView, value))
            {
                OnPropertyChanged(nameof(PageDescription));
                OnPropertyChanged(nameof(IsOverviewVisible));
                OnPropertyChanged(nameof(IsIncidentsVisible));
                OnPropertyChanged(nameof(IsScansVisible));
                OnPropertyChanged(nameof(IsSettingsVisible));
            }
        }
    }

    public string PageDescription => CurrentView switch
    {
        "Инциденты" => "Все найденные события Windows за выбранный период",
        "Сканирования" => "История локальных запусков и источники данных",
        "Настройки" => "Профили анализа, приватность и горячие клавиши",
        _ => "Последние события, которым стоит уделить внимание"
    };

    public bool HasSelectedIncident => SelectedIncident is not null;
    public bool IsOverviewVisible => CurrentView == "Обзор";
    public bool IsIncidentsVisible => CurrentView == "Инциденты";
    public bool IsScansVisible => CurrentView == "Сканирования";
    public bool IsSettingsVisible => CurrentView == "Настройки";
    public string AppVersion => "0.2.0";
    public string StoragePath => _store is LocalIncidentStore local ? local.FilePath : "Локальное хранилище";
    public string SettingsPath => _settingsStore is LocalUserSettingsStore local ? local.SettingsPath : "Локальные настройки";
    public string HistoryPath => _settingsStore is LocalUserSettingsStore local ? local.HistoryPath : "История сканирований";
    public bool CanUndoRestore => !string.IsNullOrWhiteSpace(_lastRollbackPath);

    public bool KeepHistory
    {
        get => _keepHistory;
        set
        {
            if (SetProperty(ref _keepHistory, value))
            {
                _ = PersistSettingsAsync();
            }
        }
    }

    public bool IncludeWer
    {
        get => _includeWer;
        set
        {
            if (SetProperty(ref _includeWer, value))
            {
                if (_compositeScanner is not null)
                {
                    _compositeScanner.IncludeWer = value;
                }
                _ = PersistSettingsAsync();
            }
        }
    }

    public bool HotkeysEnabled
    {
        get => _hotkeysEnabled;
        set
        {
            if (SetProperty(ref _hotkeysEnabled, value))
            {
                _ = PersistSettingsAsync();
            }
        }
    }

    public bool IsDarkTheme
    {
        get => _isDarkTheme;
        set
        {
            if (SetProperty(ref _isDarkTheme, value))
            {
                _ = PersistSettingsAsync();
            }
        }
    }

    public string SelectedProfileName
    {
        get => _selectedProfileName;
        set
        {
            if (!SetProperty(ref _selectedProfileName, value))
            {
                return;
            }

            var profile = Profiles.FirstOrDefault(item => item.Name == value);
            if (profile is not null && !_loadingSettings)
            {
                _scanPeriodDays = profile.PeriodDays;
                _includeWer = profile.IncludeWer;
                _keepHistory = profile.KeepHistory;
                if (_compositeScanner is not null)
                {
                    _compositeScanner.IncludeWer = _includeWer;
                }
                OnPropertyChanged(nameof(ScanPeriodDays));
                OnPropertyChanged(nameof(ScanPeriodLabel));
                OnPropertyChanged(nameof(IncludeWer));
                OnPropertyChanged(nameof(KeepHistory));
                _ = PersistSettingsAsync();
            }
        }
    }

    public int ScanPeriodDays
    {
        get => _scanPeriodDays;
        set
        {
            if (SetProperty(ref _scanPeriodDays, Math.Clamp(value, 1, 90)))
            {
                OnPropertyChanged(nameof(ScanPeriodLabel));
                if (!_loadingSettings)
                {
                    _ = PersistSettingsAsync();
                }
            }
        }
    }

    public string ScanPeriodLabel => string.Format("Последние {0} дней", ScanPeriodDays);
    public string SelectedIncidentReviewLabel => _isSelectedIncidentReviewed ? "Проверено" : "Требует проверки";

    public bool IsSelectedIncidentReviewed
    {
        get => _isSelectedIncidentReviewed;
        set => SetProperty(ref _isSelectedIncidentReviewed, value);
    }

    public string SelectedIncidentNote
    {
        get => _selectedIncidentNote;
        set => SetProperty(ref _selectedIncidentNote, value);
    }

    public bool IsScanning
    {
        get => _isScanning;
        private set
        {
            if (SetProperty(ref _isScanning, value))
            {
                RaiseCommandCanExecuteChanged();
            }
        }
    }

    public int ProgressValue
    {
        get => _progressValue;
        private set => SetProperty(ref _progressValue, value);
    }

    public string ProgressMessage
    {
        get => _progressMessage;
        private set => SetProperty(ref _progressMessage, value);
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public string LastScanLabel
    {
        get => _lastScanLabel;
        private set => SetProperty(ref _lastScanLabel, value);
    }

    public string SourcesSummary
    {
        get => _sourcesSummary;
        private set => SetProperty(ref _sourcesSummary, value);
    }

    public string? WarningMessage
    {
        get => _warningMessage;
        private set
        {
            if (SetProperty(ref _warningMessage, value))
            {
                OnPropertyChanged(nameof(HasWarning));
            }
        }
    }

    public bool HasWarning => !string.IsNullOrWhiteSpace(WarningMessage);

    public string? ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value))
            {
                OnPropertyChanged(nameof(HasError));
            }
        }
    }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public int CriticalCount => Incidents.Count(x => x.Severity == IncidentSeverity.Critical);
    public int WarningCount => Incidents.Count(x => x.Severity == IncidentSeverity.Warning);
    public int ReviewedCount => Incidents.Count(x => x.IsReviewed);
    public int UnreviewedCount => Incidents.Count - ReviewedCount;
    public int VisibleIncidentCount => IncidentsView.Cast<Incident>().Count();
    public bool HasNoIncidents => Incidents.Count == 0;
    public string TotalCountLabel => Incidents.Count == 1 ? "1 инцидент" : $"{Incidents.Count} инцидентов";
    public string CriticalCountLabel => CriticalCount == 1 ? "1 критичный" : $"{CriticalCount} критичных";
    public string LatestIncidentLabel => Incidents.Count == 0 ? "Нет данных" : Incidents.Max(x => x.OccurredAt).ToLocalTime().ToString("dd.MM.yyyy HH:mm");

    public async Task InitializeAsync()
    {
        if (_settingsStore is not null)
        {
            var settings = await _settingsStore.LoadSettingsAsync(_lifetime.Token);
            _loadingSettings = true;
            _selectedProfileName = settings.SelectedProfile;
            _scanPeriodDays = settings.PeriodDays;
            _includeWer = settings.IncludeWer;
            _keepHistory = settings.KeepHistory;
            _isDarkTheme = settings.IsDarkTheme;
            _hotkeysEnabled = settings.HotkeysEnabled;
            _loadingSettings = false;
            if (_compositeScanner is not null)
            {
                _compositeScanner.IncludeWer = _includeWer;
            }
            OnPropertyChanged(nameof(SelectedProfileName));
            OnPropertyChanged(nameof(ScanPeriodDays));
            OnPropertyChanged(nameof(ScanPeriodLabel));
            OnPropertyChanged(nameof(IncludeWer));
            OnPropertyChanged(nameof(KeepHistory));
            OnPropertyChanged(nameof(IsDarkTheme));
            OnPropertyChanged(nameof(HotkeysEnabled));
            ScanHistory.Clear();
            foreach (var entry in await _settingsStore.LoadHistoryAsync(_lifetime.Token))
            {
                ScanHistory.Add(entry);
            }
        }

        var saved = await _store.LoadAsync(_lifetime.Token);
        ReplaceIncidents(saved);
        if (saved.Count > 0)
        {
            StatusText = $"Загружено из локальной истории: {saved.Count}";
            LastScanLabel = LatestIncidentLabel;
        }
    }

    public void Navigate(string view)
    {
        CurrentView = view;
        if (view == "Инциденты" && SelectedIncident is null)
        {
            SelectedIncident = Incidents.FirstOrDefault();
        }
    }

    public async Task ScanAsync()
    {
        if (IsScanning)
        {
            return;
        }

        if (_compositeScanner is not null)
        {
            _compositeScanner.IncludeWer = IncludeWer;
        }

        _scanCancellation = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
        IsScanning = true;
        ErrorMessage = null;
        WarningMessage = null;
        ProgressValue = 0;
        ProgressMessage = "Подготовка источников Windows";
        StatusText = IncludeWer ? "Читаю Application Event Log и WER" : "Читаю локальный Application Event Log";

        try
        {
            var progress = new Progress<ScanProgress>(update =>
            {
                ProgressValue = update.Percent;
                ProgressMessage = string.IsNullOrWhiteSpace(update.Source)
                    ? update.Message
                    : $"{update.Source}: {update.Message}";
            });
            var result = await _scanner.ScanAsync(DateTimeOffset.Now.AddDays(-ScanPeriodDays), progress, _scanCancellation.Token);
            ReplaceIncidents(result.Incidents);
            WarningMessage = result.WarningMessage;
            LastScanLabel = result.CompletedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm");
            StatusText = result.Incidents.Count == 0
                ? "Сканирование завершено. Новых инцидентов не найдено"
                : $"Сканирование завершено. Найдено {result.Incidents.Count} инцидентов";
            SourcesSummary = result.SourceBreakdown is null || result.SourceBreakdown.Count == 0
                ? "Источники не вернули событий"
                : string.Join(" · ", result.SourceBreakdown.Select(pair => $"{pair.Key}: {pair.Value}"));
            ProgressValue = 100;
            ProgressMessage = "Готово";
            await _store.SaveAsync(Incidents, _lifetime.Token);

            if (_settingsStore is not null)
            {
                var historyEntry = new ScanHistoryEntry(
                    result.CompletedAt,
                    result.Incidents.Count,
                    result.EventsRead,
                    result.Warnings,
                    ScanPeriodLabel,
                    StatusText);
                await _settingsStore.AppendHistoryAsync(historyEntry, _lifetime.Token);
                ScanHistory.Insert(0, historyEntry);
                while (ScanHistory.Count > 50)
                {
                    ScanHistory.RemoveAt(ScanHistory.Count - 1);
                }
            }
        }
        catch (OperationCanceledException)
        {
            StatusText = "Сканирование отменено пользователем";
            ProgressMessage = "Операция отменена";
        }
        catch (Exception exception)
        {
            ErrorMessage = $"Не удалось завершить сканирование: {exception.Message}";
            StatusText = "Сканирование завершилось с ошибкой";
            ProgressMessage = "Нужна повторная попытка";
        }
        finally
        {
            IsScanning = false;
            _scanCancellation?.Dispose();
            _scanCancellation = null;
        }
    }

    private void CancelScan() => _scanCancellation?.Cancel();
    private void RequestExport() => ExportRequested?.Invoke(this, EventArgs.Empty);

    public async Task ExportSelectedIncidentAsync(string filePath)
    {
        if (SelectedIncident is null)
        {
            return;
        }

        await IncidentReportExporter.ExportMarkdownAsync(SelectedIncident, filePath, _lifetime.Token);
        StatusText = "Отчёт сохранён: " + Path.GetFileName(filePath);
    }

    public async Task CreateBackupAsync(string filePath)
    {
        if (_backupService is null)
        {
            return;
        }

        await _backupService.CreateBackupAsync(filePath, _lifetime.Token);
        StatusText = "Резервная копия сохранена: " + Path.GetFileName(filePath);
    }

    public async Task RestoreBackupAsync(string filePath)
    {
        if (_backupService is null)
        {
            return;
        }

        var result = await _backupService.RestoreAsync(filePath, _lifetime.Token);
        _lastRollbackPath = result.RollbackPath;
        OnPropertyChanged(nameof(CanUndoRestore));
        RaiseCommandCanExecuteChanged();
        await InitializeAsync();
        StatusText = $"Восстановлено файлов: {result.FilesRestored}. Undo доступен в настройках.";
    }

    private async Task UndoRestoreAsync()
    {
        if (string.IsNullOrWhiteSpace(_lastRollbackPath))
        {
            return;
        }

        var rollback = _lastRollbackPath;
        _lastRollbackPath = null;
        await RestoreBackupAsync(rollback);
        _lastRollbackPath = null;
        OnPropertyChanged(nameof(CanUndoRestore));
        RaiseCommandCanExecuteChanged();
        StatusText = "Последнее восстановление отменено";
    }

    private async Task SaveSelectedIncidentAsync()
    {
        if (SelectedIncident is null)
        {
            return;
        }

        var updated = SelectedIncident with
        {
            IsReviewed = IsSelectedIncidentReviewed,
            UserNote = SelectedIncidentNote.Trim()
        };
        var index = Incidents.IndexOf(SelectedIncident);
        if (index >= 0)
        {
            Incidents[index] = updated;
            SelectedIncident = updated;
            IncidentsView.Refresh();
            OnPropertyChanged(nameof(ReviewedCount));
            OnPropertyChanged(nameof(UnreviewedCount));
            await _store.SaveAsync(Incidents, _lifetime.Token);
            StatusText = "Статус инцидента сохранён локально";
        }
    }

    private void ReplaceIncidents(IEnumerable<Incident> incidents)
    {
        var previous = Incidents.ToDictionary(item => item.Id, StringComparer.Ordinal);
        Incidents.Clear();
        foreach (var sourceIncident in incidents.OrderByDescending(x => x.OccurredAt))
        {
            var incident = sourceIncident;
            if (previous.TryGetValue(incident.Id, out var old))
            {
                incident = incident with { IsReviewed = old.IsReviewed, UserNote = old.UserNote };
            }
            Incidents.Add(incident);
        }

        SelectedIncident = Incidents.FirstOrDefault();
        ApplicationOptions.Clear();
        ApplicationOptions.Add("Все приложения");
        foreach (var app in Incidents.Select(item => item.ApplicationName).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(item => item))
        {
            ApplicationOptions.Add(app);
        }
        if (!ApplicationOptions.Contains(ApplicationFilter))
        {
            ApplicationFilter = "Все приложения";
        }
        IncidentsView.Refresh();
        OnPropertyChanged(nameof(CriticalCount));
        OnPropertyChanged(nameof(WarningCount));
        OnPropertyChanged(nameof(ReviewedCount));
        OnPropertyChanged(nameof(UnreviewedCount));
        OnPropertyChanged(nameof(VisibleIncidentCount));
        OnPropertyChanged(nameof(TotalCountLabel));
        OnPropertyChanged(nameof(CriticalCountLabel));
        OnPropertyChanged(nameof(LatestIncidentLabel));
        OnPropertyChanged(nameof(HasNoIncidents));
    }

    private bool FilterIncident(object value)
    {
        if (value is not Incident incident)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var query = SearchText.Trim();
            if (!incident.ApplicationName.Contains(query, StringComparison.OrdinalIgnoreCase)
                && !incident.FaultingModule.Contains(query, StringComparison.OrdinalIgnoreCase)
                && !incident.ErrorCodeLabel.Contains(query, StringComparison.OrdinalIgnoreCase)
                && !incident.Summary.Contains(query, StringComparison.OrdinalIgnoreCase)
                && !incident.UserNote.Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        if (ApplicationFilter != "Все приложения" && !string.Equals(incident.ApplicationName, ApplicationFilter, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return SeverityFilter switch
        {
            "Критичные" => incident.Severity == IncidentSeverity.Critical,
            "Предупреждения" => incident.Severity == IncidentSeverity.Warning,
            "Информация" => incident.Severity == IncidentSeverity.Info,
            _ => true
        };
    }

    private void ResetFilters()
    {
        SearchText = string.Empty;
        SeverityFilter = "Все";
        ApplicationFilter = "Все приложения";
    }

    private async Task PersistSettingsAsync()
    {
        if (_loadingSettings || _settingsStore is null)
        {
            return;
        }

        try
        {
            await _settingsStore.SaveSettingsAsync(
                new UserSettings(_selectedProfileName, ScanPeriodDays, IncludeWer, KeepHistory, IsDarkTheme, HotkeysEnabled),
                _lifetime.Token);
        }
        catch (OperationCanceledException)
        {
        }
        catch (IOException)
        {
            StatusText = "Не удалось сохранить локальные настройки";
        }
    }

    private void RaiseCommandCanExecuteChanged()
    {
        if (ScanCommand is AsyncRelayCommand scan)
        {
            scan.RaiseCanExecuteChanged();
        }
        if (CancelScanCommand is RelayCommand cancel)
        {
            cancel.RaiseCanExecuteChanged();
        }
        if (ExportCommand is RelayCommand export)
        {
            export.RaiseCanExecuteChanged();
        }
        if (SaveIncidentCommand is AsyncRelayCommand save)
        {
            save.RaiseCanExecuteChanged();
        }
        if (BackupCommand is RelayCommand backup)
        {
            backup.RaiseCanExecuteChanged();
        }
        if (RestoreCommand is RelayCommand restore)
        {
            restore.RaiseCanExecuteChanged();
        }
        if (UndoRestoreCommand is AsyncRelayCommand undo)
        {
            undo.RaiseCanExecuteChanged();
        }
    }

    private bool SetProperty<T>(ref T storage, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(storage, value))
        {
            return false;
        }
        storage = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    public void Dispose() => _lifetime.Cancel();
}

public sealed class RelayCommand : ICommand
{
    private readonly Action _execute;
    private readonly Func<bool>? _canExecute;

    public RelayCommand(Action execute, Func<bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged;
    public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;
    public void Execute(object? parameter) => _execute();
    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}

public sealed class AsyncRelayCommand : ICommand
{
    private readonly Func<Task> _execute;
    private readonly Func<bool>? _canExecute;

    public AsyncRelayCommand(Func<Task> execute, Func<bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged;
    public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;
    public async void Execute(object? parameter) => await _execute();
    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}



