using Tesselware.CrashDigest.Models;
using Tesselware.CrashDigest.Services;
using Tesselware.CrashDigest.ViewModels;
using System.IO;

namespace CrashDigest.Tests;

[TestClass]
public sealed class CrashDigestTests
{
    [TestMethod]
    public void Incident_ExposesRussianSeverityAndCodeLabels()
    {
        var incident = new Incident(
            "abc",
            new DateTimeOffset(2025, 1, 2, 12, 30, 0, TimeSpan.Zero),
            "Contoso.exe",
            "Contoso",
            "1000",
            "kernelbase.dll",
            IncidentSeverity.Critical,
            "Приложение завершилось с ошибкой.",
            "Application Error",
            "0xc0000005",
            "evidence");

        Assert.AreEqual("Критичный", incident.SeverityLabel);
        Assert.AreEqual("0xc0000005", incident.ErrorCodeLabel);
        Assert.AreEqual("!", incident.SeverityGlyph);
    }

    [TestMethod]
    public async Task MainViewModel_ReplacesIncidentsAfterScan()
    {
        var expected = new[]
        {
            new Incident("one", DateTimeOffset.Now, "Demo.exe", "Demo", "1000", "demo.dll", IncidentSeverity.Critical, "Сбой приложения.", "test", "0xc0000005", "demo evidence")
        };
        var scanner = new FakeScanner(new ScanResult(expected, DateTimeOffset.Now, 1, 0));
        var store = new FakeStore();
        var viewModel = new MainViewModel(scanner, store);

        await viewModel.ScanAsync();

        Assert.HasCount(1, viewModel.Incidents);
        Assert.AreEqual(1, viewModel.CriticalCount);
        Assert.AreEqual("Сканирование завершено. Найдено 1 инцидентов", viewModel.StatusText);
        Assert.AreEqual(1, store.SaveCalls);
    }

    [TestMethod]
    public async Task IncidentReportExporter_WritesMarkdownReport()
    {
        var incident = new Incident(
            "export",
            DateTimeOffset.UtcNow,
            "Demo.exe",
            "Demo",
            "1000",
            "demo.dll",
            IncidentSeverity.Critical,
            "Сбой приложения.",
            "Application Error",
            "0xc0000005",
            "evidence excerpt");
        var filePath = Path.Combine(Path.GetTempPath(), "crashdigest-test-report.md");

        try
        {
            await IncidentReportExporter.ExportMarkdownAsync(incident, filePath, CancellationToken.None);
            var content = await File.ReadAllTextAsync(filePath);
            StringAssert.Contains(content, "Demo.exe");
            StringAssert.Contains(content, "evidence excerpt");
        }
        finally
        {
            File.Delete(filePath);
        }
    }

    [TestMethod]
    public async Task WerReportScanner_ParsesReportFixture()
    {
        var root = Path.Combine(Path.GetTempPath(), "CrashDigest-WER-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var reportDirectory = Path.Combine(root, "AppCrash_Demo_123");
        Directory.CreateDirectory(reportDirectory);
        var reportPath = Path.Combine(reportDirectory, "Report.wer");
        await File.WriteAllTextAsync(reportPath, """
            Version=1
            EventType=APPCRASH
            ReportTime=2026-12-26T05:00:00Z
            AppName=Demo.exe
            AppPath=C:\Apps\Demo.exe
            FaultingModuleName=demo.dll
            ExceptionCode=c0000005
            ReportId=fixture-report-001
            FriendlyEventName=Demo stopped working
            """);

        try
        {
            var scanner = new WerReportScanner(new[] { root });
            var result = await scanner.ScanAsync(
                new DateTimeOffset(2026, 12, 25, 0, 0, 0, TimeSpan.Zero),
                null,
                CancellationToken.None);

            Assert.HasCount(1, result.Incidents);
            Assert.AreEqual("Demo.exe", result.Incidents[0].ApplicationName);
            Assert.AreEqual("demo.dll", result.Incidents[0].FaultingModule);
            Assert.AreEqual(IncidentSeverity.Critical, result.Incidents[0].Severity);
            StringAssert.Contains(result.Incidents[0].Evidence, "fixture-report-001");
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [TestMethod]
    public async Task MainViewModel_LoadsSettingsAndFiltersIncidents()
    {
        var incidents = new[]
        {
            new Incident("critical", DateTimeOffset.Now, "Demo.exe", "Demo", "1000", "demo.dll", IncidentSeverity.Critical, "Сбой", "test", "0xc0000005", "evidence"),
            new Incident("warning", DateTimeOffset.Now.AddMinutes(-1), "Other.exe", "Other", "1001", "other.dll", IncidentSeverity.Warning, "Отчёт", "test", null, "evidence")
        };
        var scanner = new FakeScanner(new ScanResult(incidents, DateTimeOffset.Now, 2, 0));
        var settings = new FakeSettingsStore(new UserSettings("Быстрая проверка", 1, false, true, true, true));
        var viewModel = new MainViewModel(scanner, new FakeStore(), settings);

        await viewModel.InitializeAsync();
        Assert.AreEqual("Быстрая проверка", viewModel.SelectedProfileName);
        Assert.AreEqual(1, viewModel.ScanPeriodDays);
        Assert.IsTrue(viewModel.IsDarkTheme);
        await viewModel.ScanAsync();

        viewModel.SeverityFilter = "Критичные";
        Assert.AreEqual(1, viewModel.VisibleIncidentCount);
        viewModel.ApplicationFilter = "Other.exe";
        Assert.AreEqual(0, viewModel.VisibleIncidentCount);
    }

    [TestMethod]
    public async Task CompositeScanner_MergesSourcesAndReportsBreakdown()
    {
        var eventIncident = new Incident("event", DateTimeOffset.Now, "Event.exe", "Event", "1000", "event.dll", IncidentSeverity.Critical, "event", "Application Event Log", null, "event");
        var werIncident = new Incident("wer", DateTimeOffset.Now.AddMinutes(-1), "Wer.exe", "Wer", "WER", "wer.dll", IncidentSeverity.Warning, "wer", "Windows Error Reporting", null, "wer");
        var composite = new CompositeIncidentScanner(
            new FakeScanner(new ScanResult(new[] { eventIncident }, DateTimeOffset.Now, 1, 0, null, null, new Dictionary<string, int> { ["Application Event Log"] = 1 })),
            new FakeScanner(new ScanResult(new[] { werIncident }, DateTimeOffset.Now, 1, 0, null, null, new Dictionary<string, int> { ["Windows Error Reporting"] = 1 })));

        var result = await composite.ScanAsync(DateTimeOffset.Now.AddDays(-1), null, CancellationToken.None);

        Assert.HasCount(2, result.Incidents);
        Assert.AreEqual(1, result.SourceBreakdown!["Application Event Log"]);
        Assert.AreEqual(1, result.SourceBreakdown["Windows Error Reporting"]);
    }

    [TestMethod]
    public async Task LocalBackupService_RestoresFilesWithRollback()
    {
        var root = Path.Combine(Path.GetTempPath(), "CrashDigest-Backup-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var incidents = Path.Combine(root, "incidents.json");
        var settings = Path.Combine(root, "settings.json");
        var history = Path.Combine(root, "scan-history.json");
        var archive = Path.Combine(root, "backup.zip");
        await File.WriteAllTextAsync(incidents, "old incidents");
        await File.WriteAllTextAsync(settings, "old settings");
        await File.WriteAllTextAsync(history, "old history");
        var service = new LocalBackupService(incidents, settings, history);

        try
        {
            await service.CreateBackupAsync(archive, CancellationToken.None);
            await File.WriteAllTextAsync(incidents, "new incidents");
            var result = await service.RestoreAsync(archive, CancellationToken.None);

            Assert.AreEqual("old incidents", await File.ReadAllTextAsync(incidents));
            Assert.AreEqual(3, result.FilesRestored);
            Assert.IsTrue(File.Exists(result.RollbackPath));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    private sealed class FakeScanner : IIncidentScanner
    {
        private readonly ScanResult _result;
        public FakeScanner(ScanResult result) => _result = result;
        public Task<ScanResult> ScanAsync(DateTimeOffset since, IProgress<ScanProgress>? progress, CancellationToken cancellationToken)
        {
            progress?.Report(new ScanProgress(100, "Сканирование завершено", _result.EventsRead));
            return Task.FromResult(_result);
        }
    }

    private sealed class FakeStore : IIncidentStore
    {
        public int SaveCalls { get; private set; }
        public Task<IReadOnlyList<Incident>> LoadAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<Incident>>(Array.Empty<Incident>());
        public Task SaveAsync(IEnumerable<Incident> incidents, CancellationToken cancellationToken)
        {
            SaveCalls++;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeSettingsStore : IUserSettingsStore
    {
        private readonly UserSettings _settings;
        public FakeSettingsStore(UserSettings settings) => _settings = settings;
        public Task<UserSettings> LoadSettingsAsync(CancellationToken cancellationToken) => Task.FromResult(_settings);
        public Task SaveSettingsAsync(UserSettings settings, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<IReadOnlyList<ScanHistoryEntry>> LoadHistoryAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ScanHistoryEntry>>(Array.Empty<ScanHistoryEntry>());
        public Task AppendHistoryAsync(ScanHistoryEntry entry, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}




