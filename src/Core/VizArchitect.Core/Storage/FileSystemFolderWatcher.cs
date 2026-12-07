namespace VizArchitect.Core.Storage;

/// <summary>
/// Watches a folder and its subfolders, or one file, with a <see cref="FileSystemWatcher"/>. A save
/// writes many files, so it calls back once, after <see cref="QuietMilliseconds"/> with no more
/// writes. A folder that isn't there isn't watched.
/// </summary>
public sealed class FileSystemFolderWatcher : IFolderWatcher
{
  /// <summary>How long the folder must stay quiet before the watch calls back.</summary>
  public const int QuietMilliseconds = 300;

  /// <inheritdoc />
  public IDisposable Watch(string folderPath, Action touched)
  {
    return new SettlingWatch(folderPath, null, touched);
  }

  /// <inheritdoc />
  public IDisposable WatchFile(string filePath, Action touched)
  {
    string fullPath = Path.GetFullPath(filePath);
    string folderPath = Path.GetDirectoryName(fullPath)!;
    string fileName = Path.GetFileName(fullPath);
    return new SettlingWatch(folderPath, fileName, touched);
  }

  private sealed class SettlingWatch : IDisposable
  {
    private readonly Timer quietTimer;
    private readonly FileSystemWatcher? watcher;

    // With a file name, only that file in the folder is watched; without, the whole folder tree.
    public SettlingWatch(string folderPath, string? fileName, Action touched)
    {
      quietTimer = new Timer(_ => touched(), null, Timeout.Infinite, Timeout.Infinite);
      if (!Directory.Exists(folderPath))
      {
        return;
      }

      watcher = new FileSystemWatcher(folderPath);
      watcher.IncludeSubdirectories = fileName is null;
      if (fileName is not null)
      {
        watcher.Filter = fileName;
      }

      watcher.Changed += (sender, args) => RestartQuietTime();
      watcher.Created += (sender, args) => RestartQuietTime();
      watcher.Deleted += (sender, args) => RestartQuietTime();
      watcher.Renamed += (sender, args) => RestartQuietTime();
      watcher.EnableRaisingEvents = true;
    }

    public void Dispose()
    {
      watcher?.Dispose();
      quietTimer.Dispose();
    }

    private void RestartQuietTime() => quietTimer.Change(QuietMilliseconds, Timeout.Infinite);
  }
}
