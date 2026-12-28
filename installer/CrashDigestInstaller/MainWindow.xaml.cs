using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Windows;
using Forms = System.Windows.Forms;
using WpfMessageBox = System.Windows.MessageBox;

namespace Tesselware.CrashDigestInstaller;

public partial class MainWindow : Window
{
    private const string ResourceName = "Tesselware.CrashDigestInstaller.portable.zip";

    public MainWindow()
    {
        InitializeComponent();
        InstallPathBox.Text = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Programs",
            "Tesselware",
            "CrashDigest");
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        using var dialog = new Forms.FolderBrowserDialog
        {
            SelectedPath = InstallPathBox.Text,
            Description = "Выберите папку установки CrashDigest"
        };
        if (dialog.ShowDialog() == Forms.DialogResult.OK)
        {
            InstallPathBox.Text = dialog.SelectedPath;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();

    private async void Install_Click(object sender, RoutedEventArgs e)
    {
        InstallButton.IsEnabled = false;
        try
        {
            var destination = Path.GetFullPath(InstallPathBox.Text.Trim());
            if (string.IsNullOrWhiteSpace(destination))
            {
                throw new InvalidOperationException("Укажите папку установки.");
            }

            var existingExe = Path.Combine(destination, "Tesselware.CrashDigest.exe");
            if (File.Exists(existingExe))
            {
                var answer = WpfMessageBox.Show(this, "В этой папке уже есть CrashDigest. Перед обновлением будет создан backup. Продолжить?", "Обновление CrashDigest", System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Warning);
                if (answer != System.Windows.MessageBoxResult.Yes)
                {
                    InstallButton.IsEnabled = true;
                    return;
                }

                var backup = destination.TrimEnd(Path.DirectorySeparatorChar) + "-backup-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
                Directory.Move(destination, backup);
            }

            Directory.CreateDirectory(destination);
            InstallProgress.Value = 15;
            StatusText.Text = "Распаковка portable payload…";
            var tempZip = Path.Combine(Path.GetTempPath(), "crashdigest-installer-" + Guid.NewGuid().ToString("N") + ".zip");
            try
            {
                await using (var output = File.Create(tempZip))
                await using (var input = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName) ?? throw new InvalidOperationException("Embedded payload not found."))
                {
                    await input.CopyToAsync(output);
                }

                InstallProgress.Value = 55;
                ZipFile.ExtractToDirectory(tempZip, destination, true);
                InstallProgress.Value = 100;
                StatusText.Text = "Установка завершена";
            }
            finally
            {
                File.Delete(tempZip);
            }

            if (LaunchAfterInstall.IsChecked == true)
            {
                Process.Start(new ProcessStartInfo(Path.Combine(destination, "Tesselware.CrashDigest.exe")) { UseShellExecute = true });
            }

            WpfMessageBox.Show(this, "CrashDigest установлен.", "Tesselware", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
            Close();
        }
        catch (Exception exception)
        {
            StatusText.Text = "Установка завершилась ошибкой: " + exception.Message;
            WpfMessageBox.Show(this, exception.Message, "CrashDigest Setup", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            InstallButton.IsEnabled = true;
        }
    }
}

