using System.Text.Json;
using VizArchitect.Core.Storage;

namespace VizArchitect.Core.Settings;

/// <summary>
/// Keeps this machine's recent plans in one JSON file outside every system folder, keyed by each
/// system file's full path, newest first. Changes are written right away.
/// </summary>
public sealed class JsonRecentPlans : IRecentPlans
{
  /// <summary>
  /// How many recent plans are kept for each system.
  /// </summary>
  public const int MaxPerSystem = 10;

  private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
  {
    WriteIndented = true,
    IndentSize = 2,
  };

  private readonly string settingsFilePath;

  /// <summary>
  /// Creates the list, kept in the given file. The apps pass a file in the user's app-data folder.
  /// </summary>
  public JsonRecentPlans(string settingsFilePath)
  {
    this.settingsFilePath = settingsFilePath;
  }

  /// <inheritdoc />
  public async Task<IReadOnlyList<string>> For(string systemFilePath)
  {
    RecentPlansDocument document = await ReadDocument();
    if (!document.Systems.TryGetValue(systemFilePath, out List<string>? planFiles))
    {
      return Array.Empty<string>();
    }

    return planFiles;
  }

  /// <inheritdoc />
  public async Task Note(string systemFilePath, string planFilePath)
  {
    RecentPlansDocument document = await ReadDocument();
    List<string> planFiles = PlanFilesOf(document, systemFilePath);
    planFiles.Remove(planFilePath);
    planFiles.Insert(0, planFilePath);
    if (planFiles.Count > MaxPerSystem)
    {
      planFiles.RemoveRange(MaxPerSystem, planFiles.Count - MaxPerSystem);
    }

    await WriteDocument(document);
  }

  /// <inheritdoc />
  public async Task Forget(string systemFilePath, string planFilePath)
  {
    RecentPlansDocument document = await ReadDocument();
    List<string> planFiles = PlanFilesOf(document, systemFilePath);
    bool wasListed = planFiles.Remove(planFilePath);
    if (!wasListed)
    {
      return;
    }

    if (planFiles.Count == 0)
    {
      document.Systems.Remove(systemFilePath);
    }

    await WriteDocument(document);
  }

  private static List<string> PlanFilesOf(RecentPlansDocument document, string systemFilePath)
  {
    if (!document.Systems.TryGetValue(systemFilePath, out List<string>? planFiles))
    {
      planFiles = new List<string>();
      document.Systems[systemFilePath] = planFiles;
    }

    return planFiles;
  }

  private async Task<RecentPlansDocument> ReadDocument()
  {
    if (!File.Exists(settingsFilePath))
    {
      return new RecentPlansDocument(new Dictionary<string, List<string>>());
    }

    string json = await File.ReadAllTextAsync(settingsFilePath);

    try
    {
      RecentPlansDocument? document = JsonSerializer.Deserialize<RecentPlansDocument>(json, JsonOptions);
      return document ?? new RecentPlansDocument(new Dictionary<string, List<string>>());
    }
    catch (JsonException exception)
    {
      throw new IOException($"This machine's recent plans ({settingsFilePath}) can't be read: {exception.Message}", exception);
    }
  }

  private async Task WriteDocument(RecentPlansDocument document)
  {
    string? folder = Path.GetDirectoryName(settingsFilePath);
    if (folder is not null)
    {
      Directory.CreateDirectory(folder);
    }

    string json = JsonSerializer.Serialize(document, JsonOptions);
    await SafeFileWriter.Write(settingsFilePath, json);
  }

  private sealed record RecentPlansDocument(Dictionary<string, List<string>> Systems);
}
