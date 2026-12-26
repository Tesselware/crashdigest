using System.IO;
using System.Text.Json;
using Tesselware.CrashDigest.Models;

namespace Tesselware.CrashDigest.Services;

public interface IIncidentStore
{
    Task<IReadOnlyList<Incident>> LoadAsync(CancellationToken cancellationToken);
    Task SaveAsync(IEnumerable<Incident> incidents, CancellationToken cancellationToken);
}

/// <summary>
/// Stores the last local scan in the user's profile. It does not touch Windows settings.
/// </summary>
public sealed class LocalIncidentStore : IIncidentStore
{
    private readonly string _filePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Tesselware",
        "CrashDigest",
        "incidents.json");

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    public string FilePath => _filePath;

    public async Task<IReadOnlyList<Incident>> LoadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_filePath))
        {
            return Array.Empty<Incident>();
        }

        try
        {
            await using var stream = File.OpenRead(_filePath);
            return await JsonSerializer.DeserializeAsync<List<Incident>>(stream, JsonOptions, cancellationToken)
                ?? new List<Incident>();
        }
        catch (JsonException)
        {
            return Array.Empty<Incident>();
        }
        catch (IOException)
        {
            return Array.Empty<Incident>();
        }
    }

    public async Task SaveAsync(IEnumerable<Incident> incidents, CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(_filePath)!;
        Directory.CreateDirectory(directory);
        await using var stream = File.Create(_filePath);
        await JsonSerializer.SerializeAsync(stream, incidents.Take(500), JsonOptions, cancellationToken);
    }
}


