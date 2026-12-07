namespace VizArchitect.Core.Storage;

/// <summary>
/// Says when files in a folder (or its subfolders), or one file, were written, so an open system can
/// notice what other apps save.
/// </summary>
public interface IFolderWatcher
{
  /// <summary>
  /// Starts watching a folder. <paramref name="touched"/> is called once writes settle, on a
  /// worker thread.
  /// </summary>
  /// <returns>Disposing it stops the watch.</returns>
  IDisposable Watch(string folderPath, Action touched);

  /// <summary>
  /// Starts watching one file. <paramref name="touched"/> is called once writes to it settle, on a
  /// worker thread. Other files in its folder are ignored.
  /// </summary>
  /// <returns>Disposing it stops the watch.</returns>
  IDisposable WatchFile(string filePath, Action touched);
}
