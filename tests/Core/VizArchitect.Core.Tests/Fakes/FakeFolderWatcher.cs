using VizArchitect.Core.Storage;

namespace VizArchitect.Core.Tests.Fakes;

/// <summary>
/// Watches nothing: a test says when a folder was touched, and every watch on it is told.
/// </summary>
public sealed class FakeFolderWatcher : IFolderWatcher
{
  private readonly List<FolderWatch> watches = new List<FolderWatch>();

  /// <summary>The folders and files being watched now, once per watch.</summary>
  public IReadOnlyList<string> WatchedPaths => watches.Select(watch => watch.FolderPath).ToList();

  /// <inheritdoc />
  public IDisposable Watch(string folderPath, Action touched)
  {
    FolderWatch watch = new FolderWatch(folderPath, touched, watches);
    watches.Add(watch);
    return watch;
  }

  /// <inheritdoc />
  public IDisposable WatchFile(string filePath, Action touched) => Watch(filePath, touched);

  /// <summary>
  /// Tells every watch on <paramref name="folderPath"/> (a folder, or a watched file) that it was
  /// written.
  /// </summary>
  public void Touch(string folderPath)
  {
    List<FolderWatch> watching = watches.Where(watch => watch.FolderPath == folderPath).ToList();
    foreach (FolderWatch watch in watching)
    {
      watch.Touched();
    }
  }

  private sealed class FolderWatch : IDisposable
  {
    private readonly List<FolderWatch> watches;

    public FolderWatch(string folderPath, Action touched, List<FolderWatch> watches)
    {
      FolderPath = folderPath;
      Touched = touched;
      this.watches = watches;
    }

    public string FolderPath { get; }

    public Action Touched { get; }

    public void Dispose() => watches.Remove(this);
  }
}
