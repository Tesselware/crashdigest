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
}


