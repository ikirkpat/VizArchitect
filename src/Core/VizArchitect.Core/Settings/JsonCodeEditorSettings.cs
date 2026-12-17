using System.Text.Json;
using System.Text.Json.Serialization;
using VizArchitect.Core.Api;
using VizArchitect.Core.Storage;

namespace VizArchitect.Core.Settings;

/// <summary>
/// Keeps this machine's code editor settings in one JSON file outside every system folder: the
/// editor picked, whether the hint about picking one has been shown, and the change list view mode
/// last picked in the desktop (by name). Changes are written right away.
/// </summary>
public sealed class JsonCodeEditorSettings : ICodeEditorSettings
{
  private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
  {
    WriteIndented = true,
    IndentSize = 2,
    Converters = { new JsonStringEnumConverter() },
  };

  private readonly string settingsFilePath;

  /// <summary>
  /// Creates the settings, kept in the given file. The app passes a file in the user's app-data
  /// folder.
  /// </summary>
  public JsonCodeEditorSettings(string settingsFilePath)
  {
    this.settingsFilePath = settingsFilePath;
  }

  /// <inheritdoc />
  public async Task<CodeEditorChoice?> Get()
  {
    SettingsDocument document = await ReadDocument();
    return document.Editor;
  }

  /// <inheritdoc />
  public async Task Set(CodeEditorChoice editor)
  {
    SettingsDocument document = await ReadDocument();
    SettingsDocument changed = document with { Editor = editor };
    await WriteDocument(changed);
  }

  /// <inheritdoc />
  public async Task<bool> HasShownHint()
  {
    SettingsDocument document = await ReadDocument();
    return document.HasShownHint;
  }

  /// <inheritdoc />
  public async Task MarkHintShown()
  {
    SettingsDocument document = await ReadDocument();
    SettingsDocument changed = document with { HasShownHint = true };
    await WriteDocument(changed);
  }

  /// <inheritdoc />
  public async Task<ChangeListViewMode?> ChangeListViewMode()
  {
    SettingsDocument document = await ReadDocument();
    return document.ChangeListViewMode;
  }

  /// <inheritdoc />
  public async Task SetChangeListViewMode(ChangeListViewMode mode)
  {
    SettingsDocument document = await ReadDocument();
    SettingsDocument changed = document with { ChangeListViewMode = mode };
    await WriteDocument(changed);
  }

  private async Task<SettingsDocument> ReadDocument()
  {
    if (!File.Exists(settingsFilePath))
    {
      return new SettingsDocument(null, false);
    }

    string json = await File.ReadAllTextAsync(settingsFilePath);

    try
    {
      return JsonSerializer.Deserialize<SettingsDocument>(json, JsonOptions) ?? new SettingsDocument(null, false);
    }
    catch (JsonException exception)
    {
      throw new IOException($"This machine's code editor settings ({settingsFilePath}) can't be read: {exception.Message}", exception);
    }
  }

  private async Task WriteDocument(SettingsDocument document)
  {
    string? folder = Path.GetDirectoryName(settingsFilePath);
    if (folder is not null)
    {
      Directory.CreateDirectory(folder);
    }

    string json = JsonSerializer.Serialize(document, JsonOptions);
    await SafeFileWriter.Write(settingsFilePath, json);
  }

  private sealed record SettingsDocument(CodeEditorChoice? Editor, bool HasShownHint, ChangeListViewMode? ChangeListViewMode = null);
}
