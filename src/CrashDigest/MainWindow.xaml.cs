using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using Tesselware.CrashDigest.Themes;
using Tesselware.CrashDigest.ViewModels;

namespace Tesselware.CrashDigest;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private bool _isDarkTheme;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;
        Loaded += MainWindow_Loaded;
        Closing += MainWindow_Closing;
        _viewModel.ExportRequested += ViewModel_ExportRequested;
        _viewModel.BackupRequested += ViewModel_BackupRequested;
        _viewModel.RestoreRequested += ViewModel_RestoreRequested;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await _viewModel.InitializeAsync();
        if (_viewModel.IsDarkTheme != _isDarkTheme)
        {
            _isDarkTheme = _viewModel.IsDarkTheme;
            ThemeService.Apply(_isDarkTheme);
        }
    }
    private void MainWindow_Closing(object? sender, CancelEventArgs e) => _viewModel.Dispose();

    private async void ViewModel_ExportRequested(object? sender, EventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Экспорт отчёта CrashDigest",
            Filter = "Markdown report (*.md)|*.md|All files (*.*)|*.*",
            FileName = string.Format("crashdigest-{0:yyyyMMdd-HHmm}.md", DateTime.Now),
            AddExtension = true
        };

        if (dialog.ShowDialog(this) == true)
        {
            try
            {
                await _viewModel.ExportSelectedIncidentAsync(dialog.FileName);
            }
            catch (Exception exception)
            {
                MessageBox.Show(this, "Не удалось сохранить отчёт.\n" + exception.Message, "CrashDigest", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private async void ViewModel_BackupRequested(object? sender, EventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Создать резервную копию CrashDigest",
            Filter = "CrashDigest backup (*.zip)|*.zip",
            FileName = string.Format("crashdigest-backup-{0:yyyyMMdd-HHmm}.zip", DateTime.Now),
            AddExtension = true
        };
        if (dialog.ShowDialog(this) == true)
        {
            try
            {
                await _viewModel.CreateBackupAsync(dialog.FileName);
            }
            catch (Exception exception)
            {
                MessageBox.Show(this, "Не удалось создать backup.\n" + exception.Message, "CrashDigest", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private async void ViewModel_RestoreRequested(object? sender, EventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Выбрать резервную копию CrashDigest",
            Filter = "CrashDigest backup (*.zip)|*.zip|All files (*.*)|*.*",
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        var confirmation = MessageBox.Show(
            this,
            "CrashDigest создаст rollback-копию текущих данных и заменит локальные incidents, settings и scan history выбранным архивом.\n\n" +
            dialog.FileName + "\n\nПродолжить?",
            "Подтверждение восстановления",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (confirmation != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            await _viewModel.RestoreBackupAsync(dialog.FileName);
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, "Не удалось восстановить backup.\n" + exception.Message, "CrashDigest", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            return;
        }
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }

    private void ThemeButton_Click(object sender, RoutedEventArgs e)
    {
        _isDarkTheme = !_isDarkTheme;
        ThemeService.Apply(_isDarkTheme);
        _viewModel.IsDarkTheme = _isDarkTheme;
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private void NavButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement element && element.Tag is string view) _viewModel.Navigate(view);
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!_viewModel.HotkeysEnabled || Keyboard.Modifiers != ModifierKeys.Control)
        {
            if (e.Key == Key.Escape && _viewModel.IsScanning)
            {
                _viewModel.CancelScanCommand.Execute(null);
                e.Handled = true;
            }
            return;
        }

        switch (e.Key)
        {
            case Key.R:
                _viewModel.ScanCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.E:
                _viewModel.ExportCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.K:
                if (OverviewSearchBox.IsVisible)
                {
                    OverviewSearchBox.Focus();
                }
                else
                {
                    IncidentSearchBox.Focus();
                }
                e.Handled = true;
                break;
        }
    }
}
