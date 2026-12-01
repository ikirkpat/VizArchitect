namespace VizArchitect.Core.Storage;

/// <summary>
/// Watches a folder and its subfolders with a <see cref="FileSystemWatcher"/>. A save writes many
/// files, so it calls back once, after <see cref="QuietMilliseconds"/> with no more writes. A
/// folder that isn't there isn't watched.
/// </summary>
public sealed class FileSystemFolderWatcher : IFolderWatcher
{
  /// <summary>How long the folder must stay quiet before the watch calls back.</summary>
  public const int QuietMilliseconds = 300;

  /// <inheritdoc />
  public IDisposable Watch(string folderPath, Action touched)
  {
    return new SettlingWatch(folderPath, touched);
  }

  private sealed class SettlingWatch : IDisposable
  {
    private readonly Timer quietTimer;
    private readonly FileSystemWatcher? watcher;

    public SettlingWatch(string folderPath, Action touched)
    {
      quietTimer = new Timer(_ => touched(), null, Timeout.Infinite, Timeout.Infinite);
      if (!Directory.Exists(folderPath))
      {
        return;
      }

      watcher = new FileSystemWatcher(folderPath);
      watcher.IncludeSubdirectories = true;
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
