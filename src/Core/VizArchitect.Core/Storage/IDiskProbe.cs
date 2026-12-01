namespace VizArchitect.Core.Storage;

/// <summary>
/// Says what's at a path on this machine's disk, without reading it.
/// </summary>
public interface IDiskProbe
{
  /// <summary>Whether a file is at this full path.</summary>
  /// <param name="path">The full path.</param>
  bool IsFile(string path);

  /// <summary>Whether a folder is at this full path.</summary>
  /// <param name="path">The full path.</param>
  bool IsFolder(string path);
}
