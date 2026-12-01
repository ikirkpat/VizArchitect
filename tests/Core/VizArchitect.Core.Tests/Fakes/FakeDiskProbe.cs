using VizArchitect.Core.Storage;

namespace VizArchitect.Core.Tests.Fakes;

/// <summary>
/// A disk with only the files and folders a test adds, by full path.
/// </summary>
public sealed class FakeDiskProbe : IDiskProbe
{
  private readonly HashSet<string> files = new HashSet<string>();
  private readonly HashSet<string> folders = new HashSet<string>();

  /// <summary>Adds a file at this full path.</summary>
  public void AddFile(string path)
  {
    files.Add(Path.GetFullPath(path));
  }

  /// <summary>Adds a folder at this full path.</summary>
  public void AddFolder(string path)
  {
    folders.Add(Path.GetFullPath(path));
  }

  /// <inheritdoc />
  public bool IsFile(string path) => files.Contains(Path.GetFullPath(path));

  /// <inheritdoc />
  public bool IsFolder(string path) => folders.Contains(Path.GetFullPath(path));
}
