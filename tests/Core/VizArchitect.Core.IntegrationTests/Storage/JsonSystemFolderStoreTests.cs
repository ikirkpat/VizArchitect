using System.Text.Json;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;

namespace VizArchitect.Core.IntegrationTests.Storage;

public class JsonSystemFolderStoreTests
{
  [Fact]
  public void CheckFolder_AnEmptyOrMissingFolderIsUsable()
  {
    // Given
    using TempFolder temp = new TempFolder();
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    string missingFolder = temp.PathOf("not-made-yet");

    // When
    FolderCheck emptyCheck = store.CheckFolder(temp.Path);
    FolderCheck missingCheck = store.CheckFolder(missingFolder);

    // Then
    Assert.True(emptyCheck.IsUsable);
    Assert.True(missingCheck.IsUsable);
  }

  [Fact]
  public void CheckFolder_AFolderWithFilesIsNotUsable_WithAReason()
  {
    // Given
    using TempFolder temp = new TempFolder();
    File.WriteAllText(temp.PathOf("notes.txt"), "hello");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    FolderCheck check = store.CheckFolder(temp.Path);

    // Then
    Assert.False(check.IsUsable);
    Assert.False(string.IsNullOrWhiteSpace(check.Reason));
  }

  [Fact]
  public async Task Save_WritesSystemJsonWithFormatVersionIdNameDescriptionCodeLocationAndLastRefreshed()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", "Online store");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    await store.Save(system, temp.Path, new[] { ItemRef.TheSystem }, Array.Empty<ItemRef>());

    // Then
    string text = File.ReadAllText(temp.PathOf("system.json"));
    using JsonDocument json = JsonDocument.Parse(text);
    JsonElement root = json.RootElement;
    Assert.Equal(1, root.GetProperty("formatVersion").GetInt32());
    Assert.Equal("shop", root.GetProperty("id").GetString());
    Assert.Equal("Shop", root.GetProperty("name").GetString());
    Assert.Equal("Online store", root.GetProperty("description").GetString());
    Assert.Equal(JsonValueKind.Null, root.GetProperty("codeLocation").ValueKind);
    Assert.Equal(JsonValueKind.Null, root.GetProperty("lastRefreshedAt").ValueKind);
    Assert.Contains("\n  \"", text);
  }

  [Fact]
  public async Task Save_WritesOneFilePerComponentNamedByItsId_WithItsOwner()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId ordersId = ItemId.Parse("orders");
    system.AddComponent(ordersId, "Orders", "Takes orders");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    await store.Save(system, temp.Path, new[] { ItemRef.ForComponent(ordersId) }, Array.Empty<ItemRef>());

    // Then
    string text = File.ReadAllText(temp.PathOf(Path.Combine("components", "orders.json")));
    using JsonDocument json = JsonDocument.Parse(text);
    JsonElement root = json.RootElement;
    Assert.Equal("orders", root.GetProperty("id").GetString());
    Assert.Equal("Orders", root.GetProperty("name").GetString());
    Assert.Equal("Takes orders", root.GetProperty("description").GetString());
    Assert.Equal("shop", root.GetProperty("systemId").GetString());
  }

  [Fact]
  public async Task Save_DeletesTheFilesItIsToldToDelete()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId ordersId = ItemId.Parse("orders");
    system.AddComponent(ordersId, "Orders", null);
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    await store.Save(system, temp.Path, new[] { ItemRef.ForComponent(ordersId) }, Array.Empty<ItemRef>());
    system.RemoveComponent(ordersId);

    // When
    await store.Save(system, temp.Path, Array.Empty<ItemRef>(), new[] { ItemRef.ForComponent(ordersId) });

    // Then
    Assert.False(File.Exists(temp.PathOf(Path.Combine("components", "orders.json"))));
  }

  [Fact]
  public async Task Save_LeavesNoTemporaryFilesBehind()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId ordersId = ItemId.Parse("orders");
    system.AddComponent(ordersId, "Orders", null);
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    ItemRef[] files = new[] { ItemRef.TheSystem, ItemRef.ForComponent(ordersId) };

    // When
    await store.Save(system, temp.Path, files, Array.Empty<ItemRef>());

    // Then
    string[] everyFile = Directory.GetFiles(temp.Path, "*", SearchOption.AllDirectories);
    string[] expectedFiles = new[] { temp.PathOf("system.json"), temp.PathOf(Path.Combine("components", "orders.json")) };
    Assert.Equal(expectedFiles.Order(), everyFile.Order());
  }

  [Fact]
  public async Task Save_WhenTheFolderCannotBeWritten_ThrowsAndLeavesExistingFilesWhole()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string blockingFile = temp.PathOf("blocked");
    string blockingText = "not a folder";
    File.WriteAllText(blockingFile, blockingText);
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    Exception? failure = await Record.ExceptionAsync(
      () => store.Save(system, blockingFile, new[] { ItemRef.TheSystem }, Array.Empty<ItemRef>()));

    // Then
    Assert.NotNull(failure);
    Assert.Equal(blockingText, File.ReadAllText(blockingFile));
  }

  [Fact]
  public async Task Load_AfterSave_RoundTripsTheSystemItsComponentsSharedCodeLocationAndLastRefreshed()
  {
    // Given
    using TempFolder temp = new TempFolder();
    DateTimeOffset lastRefreshedAt = new DateTimeOffset(2026, 11, 24, 9, 30, 0, TimeSpan.Zero);
    ItemId systemId = ItemId.Parse("shop");
    ItemId ordersId = ItemId.Parse("orders");
    ItemId billingId = ItemId.Parse("billing");
    Component orders = new Component(ordersId, "Orders", "Takes orders", systemId);
    Component billing = new Component(billingId, "Billing", null, systemId);

    SoftwareSystem saved = SoftwareSystem.Restore(
      systemId,
      "Shop",
      "Online store",
      "../shop-code",
      lastRefreshedAt,
      new[] { orders, billing });

    JsonSystemFolderStore store = new JsonSystemFolderStore();
    ItemRef[] files = new[] { ItemRef.TheSystem, ItemRef.ForComponent(ordersId), ItemRef.ForComponent(billingId) };
    await store.Save(saved, temp.Path, files, Array.Empty<ItemRef>());

    // When
    SoftwareSystem loaded = await store.Load(temp.Path);

    // Then
    Assert.Equal(saved.Id, loaded.Id);
    Assert.Equal(saved.Name, loaded.Name);
    Assert.Equal(saved.Description, loaded.Description);
    Assert.Equal("../shop-code", loaded.SharedCodeLocation);
    Assert.Equal(lastRefreshedAt, loaded.LastRefreshedAt);
    Component loadedOrders = loaded.Components.Single(component => component.Id == ordersId);
    Component loadedBilling = loaded.Components.Single(component => component.Id == billingId);
    Assert.Equal(2, loaded.Components.Count);
    Assert.Equal(("Orders", "Takes orders"), (loadedOrders.Name, loadedOrders.Description));
    Assert.Equal(("Billing", (string?)null), (loadedBilling.Name, loadedBilling.Description));
  }

  [Fact]
  public async Task Load_AFolderWithoutSystemJson_ThrowsNotASystemFolder()
  {
    // Given
    using TempFolder temp = new TempFolder();
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When / Then
    await Assert.ThrowsAsync<SystemFolderException>(() => store.Load(temp.Path));
  }

  [Fact]
  public async Task Load_UnreadableJson_ThrowsWithTheFileName()
  {
    // Given
    using TempFolder temp = new TempFolder();
    File.WriteAllText(temp.PathOf("system.json"), "{ this isn't json");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SystemFolderException failure = await Assert.ThrowsAsync<SystemFolderException>(() => store.Load(temp.Path));

    // Then
    Assert.Contains("system.json", failure.Message);
  }

  [Fact]
  public async Task Load_ANewerFormatVersion_ThrowsSystemFolderException()
  {
    // Given
    using TempFolder temp = new TempFolder();
    int newerVersion = JsonSystemFolderStore.FormatVersion + 1;
    string json = $$"""{ "formatVersion": {{newerVersion}}, "id": "shop", "name": "Shop" }""";
    File.WriteAllText(temp.PathOf("system.json"), json);
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When / Then
    await Assert.ThrowsAsync<SystemFolderException>(() => store.Load(temp.Path));
  }
}
