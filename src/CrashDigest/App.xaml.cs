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
            var eventScanner = new WindowsEventLogScanner();
            var werScanner = new WerReportScanner();
            var compositeScanner = new CompositeIncidentScanner(eventScanner, werScanner);
            var incidentStore = new LocalIncidentStore();
            var settingsStore = new LocalUserSettingsStore();
            var viewModel = new MainViewModel(
                compositeScanner,
                incidentStore,
                settingsStore,
                compositeScanner,
                new LocalBackupService(incidentStore, settingsStore));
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
