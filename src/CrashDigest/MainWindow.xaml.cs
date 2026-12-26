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
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e) => await _viewModel.InitializeAsync();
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
}
