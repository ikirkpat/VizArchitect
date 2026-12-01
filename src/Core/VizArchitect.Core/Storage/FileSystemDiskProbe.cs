namespace VizArchitect.Core.Storage;

/// <summary>
/// <see cref="IDiskProbe"/> over this machine's file system.
/// </summary>
public sealed class FileSystemDiskProbe : IDiskProbe
{
  /// <inheritdoc />
  public bool IsFile(string path) => File.Exists(path);

  /// <inheritdoc />
  public bool IsFolder(string path) => Directory.Exists(path);
}
