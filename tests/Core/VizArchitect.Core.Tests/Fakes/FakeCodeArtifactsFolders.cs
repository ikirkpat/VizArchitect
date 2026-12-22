using VizArchitect.Core.Settings;

namespace VizArchitect.Core.Tests.Fakes;

/// <summary>
/// Keeps this machine's list of code artifacts folders in memory.
/// </summary>
public sealed class FakeCodeArtifactsFolders : ICodeArtifactsFolders
{
  private readonly Dictionary<string, string> folders = new Dictionary<string, string>();

  /// <summary>
  /// The entries now, by system file.
  /// </summary>
  public IReadOnlyDictionary<string, string> Entries => folders;

  /// <inheritdoc />
  public Task<string?> Get(string systemFilePath)
  {
    string? folder = folders.GetValueOrDefault(systemFilePath);
    return Task.FromResult(folder);
  }

  /// <inheritdoc />
  public Task<IReadOnlyDictionary<string, string>> All()
  {
    IReadOnlyDictionary<string, string> all = new Dictionary<string, string>(folders);
    return Task.FromResult(all);
  }

  /// <inheritdoc />
  public Task Set(string systemFilePath, string folder)
  {
    folders[systemFilePath] = folder;
    return Task.CompletedTask;
  }

  /// <inheritdoc />
  public Task Rename(string oldSystemFilePath, string newSystemFilePath)
  {
    if (folders.Remove(oldSystemFilePath, out string? folder))
    {
      folders[newSystemFilePath] = folder;
    }

    return Task.CompletedTask;
  }

  /// <inheritdoc />
  public Task Remove(string systemFilePath)
  {
    folders.Remove(systemFilePath);
    return Task.CompletedTask;
  }
}
