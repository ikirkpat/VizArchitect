using System.Text.Json;
using System.Text.Json.Serialization;
using VizArchitect.Core.Storage;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Settings;

/// <summary>
/// Keeps this machine's code location settings in one JSON file outside every system folder,
/// keyed by each system folder's full path. Changes are written right away.
/// </summary>
public sealed class JsonCodeLocationSettings : ICodeLocationSettings
{
  private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
  {
    WriteIndented = true,
    IndentSize = 2,
    Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
  };

  private readonly string settingsFilePath;

  /// <summary>
  /// Creates the settings, kept in the given file. The app passes a file in the user's app-data
  /// folder.
  /// </summary>
  public JsonCodeLocationSettings(string settingsFilePath)
  {
    this.settingsFilePath = settingsFilePath;
  }

  /// <inheritdoc />
  public async Task<MachineCodeLocation?> Get(string systemFolderPath)
  {
    Dictionary<string, SettingsEntry> entries = await ReadEntries();
    if (!entries.TryGetValue(KeyOf(systemFolderPath), out SettingsEntry? entry))
    {
      return null;
    }

    return new MachineCodeLocation(entry.Path, entry.PickedSource);
  }

  /// <inheritdoc />
  public async Task SetPath(string systemFolderPath, string absolutePath)
  {
    Dictionary<string, SettingsEntry> entries = await ReadEntries();
    string key = KeyOf(systemFolderPath);
    CodeLocationSource? pickedSource = entries.GetValueOrDefault(key)?.PickedSource;

    entries[key] = new SettingsEntry(absolutePath, pickedSource);
    await WriteEntries(entries);
  }

  /// <inheritdoc />
  public async Task SetPickedSource(string systemFolderPath, CodeLocationSource source)
  {
    Dictionary<string, SettingsEntry> entries = await ReadEntries();
    string key = KeyOf(systemFolderPath);
    string? path = entries.GetValueOrDefault(key)?.Path;

    entries[key] = new SettingsEntry(path, source);
    await WriteEntries(entries);
  }

  private static string KeyOf(string systemFolderPath)
  {
    string fullPath = Path.GetFullPath(systemFolderPath);
    return Path.TrimEndingDirectorySeparator(fullPath);
  }

  private async Task<Dictionary<string, SettingsEntry>> ReadEntries()
  {
    if (!File.Exists(settingsFilePath))
    {
      return new Dictionary<string, SettingsEntry>();
    }

    string json = await File.ReadAllTextAsync(settingsFilePath);

    try
    {
      return JsonSerializer.Deserialize<Dictionary<string, SettingsEntry>>(json, JsonOptions)
        ?? new Dictionary<string, SettingsEntry>();
    }
    catch (JsonException exception)
    {
      throw new IOException($"This machine's code location settings ({settingsFilePath}) can't be read: {exception.Message}", exception);
    }
  }

  private async Task WriteEntries(Dictionary<string, SettingsEntry> entries)
  {
    string? folder = Path.GetDirectoryName(settingsFilePath);
    if (folder is not null)
    {
      Directory.CreateDirectory(folder);
    }

    string json = JsonSerializer.Serialize(entries, JsonOptions);
    await SafeFileWriter.Write(settingsFilePath, json);
  }

  private sealed record SettingsEntry(string? Path, CodeLocationSource? PickedSource);
}
