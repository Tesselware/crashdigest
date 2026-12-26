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
    private readonly CancellationTokenSource _lifetime = new();
    private CancellationTokenSource? _scanCancellation;
    private Incident? _selectedIncident;
    private string _searchText = string.Empty;
    private string _currentView = "Обзор";
    private bool _isScanning;
    private bool _isDarkTheme;
    private int _progressValue;
    private string _progressMessage = "Готово к сканированию";
    private string _statusText = "История сканирования пока пуста";
    private string _lastScanLabel = "Ещё не запускалось";
    private string? _warningMessage;
    private string? _errorMessage;
    private bool _keepHistory = true;
    private int _scanPeriodDays = 7;

    public MainViewModel(IIncidentScanner scanner, IIncidentStore store)
    {
        _scanner = scanner;
        _store = store;
        Incidents = new ObservableCollection<Incident>();
        IncidentsView = CollectionViewSource.GetDefaultView(Incidents);
        IncidentsView.Filter = FilterIncident;
        ScanCommand = new AsyncRelayCommand(ScanAsync, () => !IsScanning);
        CancelScanCommand = new RelayCommand(CancelScan, () => IsScanning);
        ClearSearchCommand = new RelayCommand(() => SearchText = string.Empty);
        ExportCommand = new RelayCommand(RequestExport, () => HasSelectedIncident);
        ScanPeriodOptions = new ObservableCollection<int> { 1, 7, 30 };
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<Incident> Incidents { get; }
    public ICollectionView IncidentsView { get; }
    public ICommand ScanCommand { get; }
    public ICommand CancelScanCommand { get; }
    public ICommand ClearSearchCommand { get; }
    public ICommand ExportCommand { get; }
    public ObservableCollection<int> ScanPeriodOptions { get; }
    public event EventHandler? ExportRequested;

    public Incident? SelectedIncident
    {
        get => _selectedIncident;
        set
        {
            if (SetProperty(ref _selectedIncident, value))
            {
                OnPropertyChanged(nameof(HasSelectedIncident));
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
        "Инциденты" => "Все найденные события Windows за последние 7 дней",
        "Сканирования" => "История локальных запусков CrashDigest",
        "Настройки" => "Локальные параметры и политика хранения",
        _ => "Последние события, которым стоит уделить внимание"
    };

    public bool HasSelectedIncident => SelectedIncident is not null;
    public bool IsOverviewVisible => CurrentView == "Обзор";
    public bool IsIncidentsVisible => CurrentView == "Инциденты";
    public bool IsScansVisible => CurrentView == "Сканирования";
    public bool IsSettingsVisible => CurrentView == "Настройки";
    public string AppVersion => "0.1.0";
    public string StoragePath => _store is LocalIncidentStore local
        ? local.FilePath
        : "Локальное хранилище";

    public bool KeepHistory
    {
        get => _keepHistory;
        set => SetProperty(ref _keepHistory, value);
    }

    public int ScanPeriodDays
    {
        get => _scanPeriodDays;
        set
        {
            if (SetProperty(ref _scanPeriodDays, value))
            {
                OnPropertyChanged(nameof(ScanPeriodLabel));
            }
        }
    }

    public string ScanPeriodLabel => string.Format("Последние {0} дней", ScanPeriodDays);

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

    public bool IsDarkTheme
    {
        get => _isDarkTheme;
        set => SetProperty(ref _isDarkTheme, value);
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
    public int VisibleIncidentCount => IncidentsView.Cast<Incident>().Count();
    public bool HasNoIncidents => Incidents.Count == 0;
    public string TotalCountLabel => Incidents.Count == 1 ? "1 инцидент" : $"{Incidents.Count} инцидентов";
    public string CriticalCountLabel => CriticalCount == 1 ? "1 критичный" : $"{CriticalCount} критичных";
    public string LatestIncidentLabel => Incidents.Count == 0 ? "Нет данных" : Incidents.Max(x => x.OccurredAt).ToLocalTime().ToString("dd.MM.yyyy HH:mm");

    public async Task InitializeAsync()
    {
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

        _scanCancellation = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
        IsScanning = true;
        ErrorMessage = null;
        WarningMessage = null;
        ProgressValue = 0;
        ProgressMessage = "Подготовка журнала Application";
        StatusText = "Читаю локальные события Windows";

        try
        {
            var progress = new Progress<ScanProgress>(update =>
            {
                ProgressValue = update.Percent;
                ProgressMessage = update.Message;
            });
            var result = await _scanner.ScanAsync(DateTimeOffset.Now.AddDays(-ScanPeriodDays), progress, _scanCancellation.Token);
            ReplaceIncidents(result.Incidents);
            WarningMessage = result.WarningMessage;
            LastScanLabel = result.CompletedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm");
            StatusText = result.Incidents.Count == 0
                ? "Сканирование завершено. Новых инцидентов не найдено"
                : $"Сканирование завершено. Найдено {result.Incidents.Count} инцидентов";
            ProgressValue = 100;
            ProgressMessage = "Готово";
            if (KeepHistory)
            {
                await _store.SaveAsync(Incidents, _lifetime.Token);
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

    private void ReplaceIncidents(IEnumerable<Incident> incidents)
    {
        Incidents.Clear();
        foreach (var incident in incidents.OrderByDescending(x => x.OccurredAt))
        {
            Incidents.Add(incident);
        }

        SelectedIncident = Incidents.FirstOrDefault();
        IncidentsView.Refresh();
        OnPropertyChanged(nameof(CriticalCount));
        OnPropertyChanged(nameof(WarningCount));
        OnPropertyChanged(nameof(VisibleIncidentCount));
        OnPropertyChanged(nameof(TotalCountLabel));
        OnPropertyChanged(nameof(CriticalCountLabel));
        OnPropertyChanged(nameof(LatestIncidentLabel));
        OnPropertyChanged(nameof(HasNoIncidents));
    }

    private bool FilterIncident(object value)
    {
        if (value is not Incident incident || string.IsNullOrWhiteSpace(SearchText))
        {
            return true;
        }

        var query = SearchText.Trim();
        return incident.ApplicationName.Contains(query, StringComparison.OrdinalIgnoreCase)
            || incident.FaultingModule.Contains(query, StringComparison.OrdinalIgnoreCase)
            || incident.ErrorCodeLabel.Contains(query, StringComparison.OrdinalIgnoreCase)
            || incident.Summary.Contains(query, StringComparison.OrdinalIgnoreCase);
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




