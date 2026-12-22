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
    FolderStamp first = store.StampOf(temp.Places, Array.Empty<string>());

    // When
    File.WriteAllText(temp.PathOf(JsonSystemFolderStore.EditLockFileName), "{ \"holder\": \"desktop\" }");
    File.WriteAllText(temp.PathOf("shop.vas.saving"), "{ half");
    FolderStamp withLockFile = store.StampOf(temp.Places, Array.Empty<string>());
    File.WriteAllText(temp.PathOf(Path.Combine("components", "orders.json")), "{ \"name\": \"Orders\" }");
    FolderStamp afterWrite = store.StampOf(temp.Places, Array.Empty<string>());

    // Then
    Assert.Equal(first, withLockFile);
    Assert.NotEqual(first, afterWrite);
  }

  [Fact]
  public void StampOf_AFlowFileChanges_TheStampMoves()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string flowsFolder = temp.PathOf(Path.Combine("flows", "orders.api"));
    Directory.CreateDirectory(flowsFolder);
    File.WriteAllText(temp.PathOf("shop.vas"), "{}");
    string flowFile = Path.Combine(flowsFolder, "Service.Place-9c1f0a7e42b3.json");
    File.WriteAllText(flowFile, "{\"member\":\"M:Orders.Service.Place\"}");
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    FolderStamp before = store.StampOf(temp.Places, Array.Empty<string>());

    // When
    File.WriteAllText(flowFile, "{\"member\":\"M:Orders.Service.Place\",\"steps\":[{\"key\":\"0\"}]}");
    FolderStamp after = store.StampOf(temp.Places, Array.Empty<string>());

    // Then
    Assert.NotEqual(before, after);
  }

  [Fact]
  public void StampOf_WithAPlanFileElsewhere_ChangesWhenThatFileChanges()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string systemFolder = temp.PathOf("shop");
    SystemPlaces systemPlaces = SystemPlaces.Shared(systemFolder);
    Directory.CreateDirectory(systemFolder);
    File.WriteAllText(Path.Combine(systemFolder, "shop.vas"), "{}");
    string planFile = temp.PathOf("payments.vap");
    File.WriteAllText(planFile, "{}");
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    FolderStamp before = store.StampOf(systemPlaces, new[] { planFile });

    // When
    File.WriteAllText(planFile, "{ \"id\": \"payments\" }");
    FolderStamp after = store.StampOf(systemPlaces, new[] { planFile });

    // Then
    Assert.NotEqual(before, after);
  }

  [Fact]
  public async Task StampOf_AfterTheSystemFileIsRenamed_Changes()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    await store.Save(system, temp.Places, new[] { ItemRef.TheSystem }, Array.Empty<ItemRef>());
    FolderStamp before = store.StampOf(temp.Places, Array.Empty<string>());
    system.EditDetails(ItemId.Parse("store"), "Shop", null);

    // When
    await store.Save(system, temp.Places, new[] { ItemRef.TheSystem }, Array.Empty<ItemRef>());
    FolderStamp after = store.StampOf(temp.Places, Array.Empty<string>());

    // Then
    Assert.NotEqual(before, after);
  }
}
