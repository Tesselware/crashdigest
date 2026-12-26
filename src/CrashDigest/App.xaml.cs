using System.IO;
using System.Windows;
using Tesselware.CrashDigest.Services;
using Tesselware.CrashDigest.ViewModels;

namespace Tesselware.CrashDigest;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            var viewModel = new MainViewModel(new WindowsEventLogScanner(), new LocalIncidentStore());
            var window = new MainWindow(viewModel);
            MainWindow = window;
            window.Show();
        }
        catch (Exception exception)
        {
            File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "startup-error.txt"), exception.ToString());
            MessageBox.Show(exception.Message, "CrashDigest", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }
}
