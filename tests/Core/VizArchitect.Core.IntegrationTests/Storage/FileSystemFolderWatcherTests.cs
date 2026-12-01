using VizArchitect.Core.Storage;

namespace VizArchitect.Core.IntegrationTests.Storage;

public class FileSystemFolderWatcherTests
{
  [Fact]
  public async Task Watch_RaisesTouchedOnceAfterFilesInTheFolderAreWritten()
  {
    // Given
    using TempFolder temp = new TempFolder();
    Directory.CreateDirectory(temp.PathOf("components"));
    FileSystemFolderWatcher watcher = new FileSystemFolderWatcher();
    int timesTouched = 0;
    using IDisposable watch = watcher.Watch(temp.Path, () => Interlocked.Increment(ref timesTouched));

    // When
    File.WriteAllText(temp.PathOf("system.json"), "{}");
    File.WriteAllText(temp.PathOf(Path.Combine("components", "orders.json")), "{}");
    File.WriteAllText(temp.PathOf(Path.Combine("components", "billing.json")), "{}");
    await Task.Delay(FileSystemFolderWatcher.QuietMilliseconds * 5, TestContext.Current.CancellationToken);

    // Then
    Assert.Equal(1, timesTouched);
  }
}
