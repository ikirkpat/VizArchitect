using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.IntegrationTests.Storage;

public class JsonSystemFolderStoreStampTests
{
  [Fact]
  public void StampOf_ChangesWhenAFileIsWritten_AndIgnoresTheLockFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    Directory.CreateDirectory(temp.PathOf("components"));
    File.WriteAllText(temp.PathOf("shop.vas"), "{}");
    File.WriteAllText(temp.PathOf(Path.Combine("components", "orders.json")), "{}");
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    FolderStamp first = store.StampOf(temp.Path);

    // When
    File.WriteAllText(temp.PathOf(JsonSystemFolderStore.EditLockFileName), "{ \"holder\": \"desktop\" }");
    File.WriteAllText(temp.PathOf("shop.vas.saving"), "{ half");
    FolderStamp withLockFile = store.StampOf(temp.Path);
    File.WriteAllText(temp.PathOf(Path.Combine("components", "orders.json")), "{ \"name\": \"Orders\" }");
    FolderStamp afterWrite = store.StampOf(temp.Path);

    // Then
    Assert.Equal(first, withLockFile);
    Assert.NotEqual(first, afterWrite);
  }

  [Fact]
  public async Task StampOf_AfterTheSystemFileIsRenamed_Changes()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    await store.Save(system, temp.Path, new[] { ItemRef.TheSystem }, Array.Empty<ItemRef>());
    FolderStamp before = store.StampOf(temp.Path);
    system.EditDetails(ItemId.Parse("store"), "Shop", null);

    // When
    await store.Save(system, temp.Path, new[] { ItemRef.TheSystem }, Array.Empty<ItemRef>());
    FolderStamp after = store.StampOf(temp.Path);

    // Then
    Assert.NotEqual(before, after);
  }
}
