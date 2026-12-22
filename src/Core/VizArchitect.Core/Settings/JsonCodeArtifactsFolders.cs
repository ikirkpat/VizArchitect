using System.Text.Json;
using VizArchitect.Core.Storage;

namespace VizArchitect.Core.Settings;

/// <summary>
/// Keeps this machine's list of code artifacts folders in one JSON file outside every system
/// folder, <c>{ "folders": { "&lt;system file&gt;": "&lt;folder&gt;" } }</c>. Changes are written right
/// away.
/// </summary>
public sealed class JsonCodeArtifactsFolders : ICodeArtifactsFolders
{
  private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
  {
    WriteIndented = true,
    IndentSize = 2,
  };

  private readonly string listFilePath;

  /// <summary>
  /// Creates the list, kept in the given file. The apps pass a file in the user's app-data folder.
  /// </summary>
  public JsonCodeArtifactsFolders(string listFilePath)
  {
    this.listFilePath = listFilePath;
  }

  /// <inheritdoc />
  public async Task<string?> Get(string systemFilePath)
  {
    CodeArtifactsFoldersDocument document = await ReadDocument();
    if (!document.Folders.TryGetValue(systemFilePath, out string? folder))
    {
      return null;
    }

    return folder;
  }

  /// <inheritdoc />
  public async Task<IReadOnlyDictionary<string, string>> All()
  {
    CodeArtifactsFoldersDocument document = await ReadDocument();
    return document.Folders;
  }

  /// <inheritdoc />
  public async Task Set(string systemFilePath, string folder)
  {
    CodeArtifactsFoldersDocument document = await ReadDocument();
    document.Folders[systemFilePath] = folder;
    await WriteDocument(document);
  }

  /// <inheritdoc />
  public async Task Rename(string oldSystemFilePath, string newSystemFilePath)
  {
    CodeArtifactsFoldersDocument document = await ReadDocument();
    if (!document.Folders.Remove(oldSystemFilePath, out string? folder))
    {
      return;
    }

    document.Folders[newSystemFilePath] = folder;
    await WriteDocument(document);
  }

  /// <inheritdoc />
  public async Task Remove(string systemFilePath)
  {
    CodeArtifactsFoldersDocument document = await ReadDocument();
    if (!document.Folders.Remove(systemFilePath))
    {
      return;
    }

    await WriteDocument(document);
  }

  private async Task<CodeArtifactsFoldersDocument> ReadDocument()
  {
    if (!File.Exists(listFilePath))
    {
      return new CodeArtifactsFoldersDocument(new Dictionary<string, string>());
    }

    string json = await File.ReadAllTextAsync(listFilePath);

    try
    {
      CodeArtifactsFoldersDocument? document = JsonSerializer.Deserialize<CodeArtifactsFoldersDocument>(json, JsonOptions);
      return document ?? new CodeArtifactsFoldersDocument(new Dictionary<string, string>());
    }
    catch (JsonException exception)
    {
      throw new IOException($"This machine's list of code artifacts folders ({listFilePath}) can't be read: {exception.Message}", exception);
    }
  }

  private async Task WriteDocument(CodeArtifactsFoldersDocument document)
  {
    string? folder = Path.GetDirectoryName(listFilePath);
    if (folder is not null)
    {
      Directory.CreateDirectory(folder);
    }

    string json = JsonSerializer.Serialize(document, JsonOptions);
    await SafeFileWriter.Write(listFilePath, json);
  }

  private sealed record CodeArtifactsFoldersDocument(Dictionary<string, string> Folders);
}
