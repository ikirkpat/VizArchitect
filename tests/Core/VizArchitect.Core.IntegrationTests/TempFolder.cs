using VizArchitect.Core.Storage;

namespace VizArchitect.Core.IntegrationTests;

/// <summary>
/// A unique folder under the OS temp folder, deleted with everything in it on dispose.
/// </summary>
public sealed class TempFolder : IDisposable
{
  private const string FolderPrefix = "vizarchitect-tests-";

  /// <summary>
  /// Makes a new, empty folder.
  /// </summary>
  public TempFolder()
  {
    string folderName = FolderPrefix + Guid.NewGuid().ToString("N");
    Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), folderName);
    Directory.CreateDirectory(Path);
  }

  /// <summary>
  /// The folder's full path.
  /// </summary>
  public string Path { get; }

  /// <summary>
  /// The folder as a system folder that keeps its code artifacts in itself.
  /// </summary>
  public SystemPlaces Places => SystemPlaces.Shared(Path);

  /// <summary>
  /// A path inside the folder; nothing is created.
  /// </summary>
  public string PathOf(string relativePath) => System.IO.Path.Combine(Path, relativePath);

  /// <inheritdoc />
  public void Dispose()
  {
    if (!Directory.Exists(Path))
    {
      return;
    }

    Directory.Delete(Path, true);
  }
}
