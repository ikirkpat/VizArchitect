using System.Text.Json;
using VizArchitect.Core.Api;

namespace VizArchitect.Core.Settings;

/// <summary>
/// Keeps this machine's generation settings in one JSON file outside every system folder. Nothing
/// in the app writes it yet; it's edited by hand. A missing file, or a value that isn't a whole
/// number of 1 or more, quietly gives the default, so generating never fails because of it.
/// </summary>
public sealed class JsonGenerationSettings : IGenerationSettings
{
  /// <summary>How many build units a run reads at once when the file doesn't say.</summary>
  public const int DefaultBuildUnitsAtOnce = 5;

  private const string BuildUnitsAtOnceName = "buildUnitsAtOnce";

  private readonly string settingsFilePath;

  /// <summary>
  /// Creates the settings, kept in the given file. The apps pass a file in the user's app-data
  /// folder.
  /// </summary>
  public JsonGenerationSettings(string settingsFilePath)
  {
    this.settingsFilePath = settingsFilePath;
  }

  /// <inheritdoc />
  public async Task<int> BuildUnitsAtOnce()
  {
    if (!File.Exists(settingsFilePath))
    {
      return DefaultBuildUnitsAtOnce;
    }

    string json = await File.ReadAllTextAsync(settingsFilePath);
    int? fromFile = BuildUnitsAtOnceIn(json);
    if (fromFile is null || fromFile < GenerationLimit.Minimum)
    {
      return DefaultBuildUnitsAtOnce;
    }

    return fromFile.Value;
  }

  // The whole number the JSON gives for the setting, or null when it gives none.
  private static int? BuildUnitsAtOnceIn(string json)
  {
    try
    {
      using JsonDocument document = JsonDocument.Parse(json);
      if (document.RootElement.ValueKind != JsonValueKind.Object)
      {
        return null;
      }

      if (!document.RootElement.TryGetProperty(BuildUnitsAtOnceName, out JsonElement value))
      {
        return null;
      }

      if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out int number))
      {
        return null;
      }

      return number;
    }
    catch (JsonException)
    {
      return null;
    }
  }
}
