using VizArchitect.Core.Storage;

namespace VizArchitect.Core.IntegrationTests.Storage;

public class JsonSystemFolderStoreStampTests
{
  [Fact]
  public void StampOf_ChangesWhenAFileIsWritten_AndIgnoresTheLockFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    Directory.CreateDirectory(temp.PathOf("components"));
    File.WriteAllText(temp.PathOf("system.json"), "{}");
    File.WriteAllText(temp.PathOf(Path.Combine("components", "orders.json")), "{}");
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    FolderStamp first = store.StampOf(temp.Path);

    // When
    File.WriteAllText(temp.PathOf(JsonSystemFolderStore.EditLockFileName), "{ \"holder\": \"desktop\" }");
    File.WriteAllText(temp.PathOf("system.json.saving"), "{ half");
    FolderStamp withLockFile = store.StampOf(temp.Path);
    File.WriteAllText(temp.PathOf(Path.Combine("components", "orders.json")), "{ \"name\": \"Orders\" }");
    FolderStamp afterWrite = store.StampOf(temp.Path);

    // Then
    Assert.Equal(first, withLockFile);
    Assert.NotEqual(first, afterWrite);
  }
}
