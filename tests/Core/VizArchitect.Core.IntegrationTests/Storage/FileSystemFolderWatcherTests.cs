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
    File.WriteAllText(temp.PathOf("shop.vas"), "{}");
    File.WriteAllText(temp.PathOf(Path.Combine("components", "orders.json")), "{}");
    File.WriteAllText(temp.PathOf(Path.Combine("components", "billing.json")), "{}");
    await Task.Delay(FileSystemFolderWatcher.QuietMilliseconds * 5, TestContext.Current.CancellationToken);

    // Then
    Assert.Equal(1, timesTouched);
  }

  [Fact]
  public async Task WatchFile_TheFileChanges_CallsBackOnce()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string planFile = temp.PathOf("payments.vap");
    File.WriteAllText(planFile, "{}");
    FileSystemFolderWatcher watcher = new FileSystemFolderWatcher();
    int timesTouched = 0;
    using IDisposable watch = watcher.WatchFile(planFile, () => Interlocked.Increment(ref timesTouched));

    // When
    File.WriteAllText(planFile, "{ \"id\": \"payments\" }");
    File.WriteAllText(planFile, "{ \"id\": \"payments\", \"title\": \"Payments\" }");
    await Task.Delay(FileSystemFolderWatcher.QuietMilliseconds * 5, TestContext.Current.CancellationToken);

    // Then
    Assert.Equal(1, timesTouched);
  }

  [Fact]
  public async Task WatchFile_AnotherFileInTheFolderChanges_DoesNotCallBack()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string planFile = temp.PathOf("payments.vap");
    File.WriteAllText(planFile, "{}");
    FileSystemFolderWatcher watcher = new FileSystemFolderWatcher();
    int timesTouched = 0;
    using IDisposable watch = watcher.WatchFile(planFile, () => Interlocked.Increment(ref timesTouched));

    // When
    File.WriteAllText(temp.PathOf("notes.txt"), "Ship it.");
    await Task.Delay(FileSystemFolderWatcher.QuietMilliseconds * 5, TestContext.Current.CancellationToken);

    // Then
    Assert.Equal(0, timesTouched);
  }
}
