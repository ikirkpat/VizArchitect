using System.Text.Json;
using System.Text.Json.Nodes;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.IntegrationTests.Storage;

public class JsonSystemFolderStoreTests
{
  private static readonly ItemId ShopId = ItemId.Parse("shop");
  private static readonly ItemId PaymentsId = ItemId.Parse("payments");
  private static readonly ItemId EmailId = ItemId.Parse("email");
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly ItemId CoreId = ItemId.Parse("core");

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
  public async Task Save_WritesTheSystemFileWithFormatVersionIdNameDescriptionCodeLocationAndLastRefreshed()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", "Online store");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    await store.Save(system, temp.Places, new[] { ItemRef.TheSystem }, Array.Empty<ItemRef>());

    // Then
    string text = File.ReadAllText(temp.PathOf("shop.vas"));
    using JsonDocument json = JsonDocument.Parse(text);
    JsonElement root = json.RootElement;
    Assert.Equal(JsonSystemFolderStore.FormatVersion, root.GetProperty("formatVersion").GetInt32());
    Assert.Equal("shop", root.GetProperty("id").GetString());
    Assert.Equal("Shop", root.GetProperty("name").GetString());
    Assert.Equal("Online store", root.GetProperty("description").GetString());
    Assert.Equal(JsonValueKind.Null, root.GetProperty("codeLocation").ValueKind);
    Assert.Equal(JsonValueKind.Null, root.GetProperty("lastRefreshedAt").ValueKind);
    Assert.Contains("\n  \"", text);
  }

  [Fact]
  public async Task Save_NewSystem_WritesTheSystemFileNamedAfterItsId()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("orders-api"), "Orders API", null);
    system.AddComponent(OrdersId, "Orders", null);
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    ItemRef[] filesToWrite = new[] { ItemRef.TheSystem, ItemRef.ForComponent(OrdersId) };

    // When
    await store.Save(system, temp.Places, filesToWrite, Array.Empty<ItemRef>());

    // Then
    Assert.True(File.Exists(temp.PathOf("orders-api.vas")));
    Assert.True(File.Exists(temp.PathOf(Path.Combine("components", "orders.json"))));
    Assert.False(File.Exists(temp.PathOf("system.json")));
  }

  [Fact]
  public async Task Save_NewSystem_SystemFileHoldsTheSystemDocument()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("orders-api"), "Orders API", "Takes orders");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    await store.Save(system, temp.Places, new[] { ItemRef.TheSystem }, Array.Empty<ItemRef>());

    // Then
    using JsonDocument json = JsonDocument.Parse(File.ReadAllText(temp.PathOf("orders-api.vas")));
    JsonElement root = json.RootElement;
    Assert.Equal(JsonSystemFolderStore.FormatVersion, root.GetProperty("formatVersion").GetInt32());
    Assert.Equal("orders-api", root.GetProperty("id").GetString());
    Assert.Equal("Orders API", root.GetProperty("name").GetString());
    Assert.Equal("Takes orders", root.GetProperty("description").GetString());
  }

  [Fact]
  public async Task Save_AfterTheIdChanged_RenamesTheSystemFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    await store.Save(system, temp.Places, new[] { ItemRef.TheSystem }, Array.Empty<ItemRef>());
    system.EditDetails(ItemId.Parse("store"), "Store", null);

    // When
    await store.Save(system, temp.Places, new[] { ItemRef.TheSystem }, Array.Empty<ItemRef>());

    // Then
    Assert.True(File.Exists(temp.PathOf("store.vas")));
    Assert.False(File.Exists(temp.PathOf("shop.vas")));
    SoftwareSystem loaded = await store.Load(temp.Places);
    Assert.Equal(ItemId.Parse("store"), loaded.Id);
  }

  [Fact]
  public async Task Save_WithAHandNamedSystemFile_RenamesItToTheId()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    await store.Save(system, temp.Places, new[] { ItemRef.TheSystem }, Array.Empty<ItemRef>());
    File.Move(temp.PathOf("shop.vas"), temp.PathOf("my-system.vas"));

    // When
    await store.Save(system, temp.Places, new[] { ItemRef.TheSystem }, Array.Empty<ItemRef>());

    // Then
    string[] systemFiles = Directory.GetFiles(temp.Path, "*.vas");
    Assert.Equal(new[] { temp.PathOf("shop.vas") }, systemFiles);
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
    await store.Save(system, temp.Places, new[] { ItemRef.ForComponent(ordersId) }, Array.Empty<ItemRef>());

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
    await store.Save(system, temp.Places, new[] { ItemRef.ForComponent(ordersId) }, Array.Empty<ItemRef>());
    system.RemoveComponent(ordersId);

    // When
    await store.Save(system, temp.Places, Array.Empty<ItemRef>(), new[] { ItemRef.ForComponent(ordersId) });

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
    await store.Save(system, temp.Places, files, Array.Empty<ItemRef>());

    // Then
    string[] everyFile = Directory.GetFiles(temp.Path, "*", SearchOption.AllDirectories);
    string[] expectedFiles = new[] { temp.PathOf("shop.vas"), temp.PathOf(Path.Combine("components", "orders.json")) };
    Assert.Equal(expectedFiles.Order(), everyFile.Order());
  }

  [Fact]
  public async Task Save_WhenTheFolderCannotBeWritten_ThrowsAndLeavesExistingFilesWhole()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string blockingFile = temp.PathOf("blocked");
    SystemPlaces blockingPlaces = SystemPlaces.Shared(blockingFile);
    string blockingText = "not a folder";
    File.WriteAllText(blockingFile, blockingText);
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    Exception? failure = await Record.ExceptionAsync(
      () => store.Save(system, blockingPlaces, new[] { ItemRef.TheSystem }, Array.Empty<ItemRef>()));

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
    await store.Save(saved, temp.Places, files, Array.Empty<ItemRef>());

    // When
    SoftwareSystem loaded = await store.Load(temp.Places);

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
  public void SystemFileIn_FolderWithOneVasFile_GivesItsFullPath()
  {
    // Given
    using TempFolder temp = new TempFolder();
    File.WriteAllText(temp.PathOf("anything.vas"), "{}");
    Directory.CreateDirectory(temp.PathOf("components"));
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    string systemFilePath = store.SystemFileIn(temp.Path);

    // Then
    Assert.Equal(temp.PathOf("anything.vas"), systemFilePath);
  }

  [Fact]
  public void SystemFileIn_FolderWithNoVasFile_ThrowsSystemFolderExceptionSayingSo()
  {
    // Given
    using TempFolder temp = new TempFolder();
    File.WriteAllText(temp.PathOf("system.json"), """{ "formatVersion": 5, "id": "shop", "name": "Shop" }""");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SystemFolderException failure = Assert.Throws<SystemFolderException>(() => store.SystemFileIn(temp.Path));

    // Then
    Assert.Equal(JsonSystemFolderStore.NoSystemFileMessage, failure.Message);
  }

  [Fact]
  public void SystemFileIn_FolderWithTwoVasFiles_ThrowsSystemFolderExceptionNamingThem()
  {
    // Given
    using TempFolder temp = new TempFolder();
    File.WriteAllText(temp.PathOf("shop.vas"), "{}");
    File.WriteAllText(temp.PathOf("store.vas"), "{}");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SystemFolderException failure = Assert.Throws<SystemFolderException>(() => store.SystemFileIn(temp.Path));

    // Then
    Assert.Contains("shop.vas", failure.Message);
    Assert.Contains("store.vas", failure.Message);
  }

  [Fact]
  public async Task SystemNameIn_FolderWithASystem_GivesItsName()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = new SoftwareSystem(ShopId, "Online Shop", null);
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    await store.Save(system, temp.Places, new[] { ItemRef.TheSystem }, Array.Empty<ItemRef>());

    // When
    string name = await store.SystemNameIn(temp.Path);

    // Then
    Assert.Equal("Online Shop", name);
  }

  [Fact]
  public void FolderOf_TheFoldersOnlyVasFile_GivesTheFolder()
  {
    // Given
    using TempFolder temp = new TempFolder();
    File.WriteAllText(temp.PathOf("shop.vas"), "{}");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    string folderPath = store.FolderOf(temp.PathOf("shop.vas"));

    // Then
    Assert.Equal(temp.Path, folderPath);
  }

  [Fact]
  public void FolderOf_AFileNotEndingInVas_ThrowsNotASystemFileMessage()
  {
    // Given
    using TempFolder temp = new TempFolder();
    File.WriteAllText(temp.PathOf("system.json"), "{}");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SystemFolderException failure = Assert.Throws<SystemFolderException>(() => store.FolderOf(temp.PathOf("system.json")));

    // Then
    string expected = string.Format(JsonSystemFolderStore.NotASystemFileMessageFormat, "system.json");
    Assert.Equal(expected, failure.Message);
  }

  [Fact]
  public void FolderOf_AVasFileThatIsntThere_ThrowsNoSuchFileMessage()
  {
    // Given
    using TempFolder temp = new TempFolder();
    File.WriteAllText(temp.PathOf("shop.vas"), "{}");
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    string missingFile = temp.PathOf("store.vas");

    // When
    SystemFolderException failure = Assert.Throws<SystemFolderException>(() => store.FolderOf(missingFile));

    // Then
    string expected = string.Format(JsonSystemFolderStore.NoSuchSystemFileMessageFormat, missingFile);
    Assert.Equal(expected, failure.Message);
  }

  [Fact]
  public void FolderOf_AVasFileBesideAnother_ThrowsSeveralFilesMessage()
  {
    // Given
    using TempFolder temp = new TempFolder();
    File.WriteAllText(temp.PathOf("shop.vas"), "{}");
    File.WriteAllText(temp.PathOf("store.vas"), "{}");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SystemFolderException failure = Assert.Throws<SystemFolderException>(() => store.FolderOf(temp.PathOf("shop.vas")));

    // Then
    string expected = string.Format(JsonSystemFolderStore.SeveralSystemFilesMessageFormat, "shop.vas, store.vas");
    Assert.Equal(expected, failure.Message);
  }

  [Fact]
  public async Task Load_FolderWithAHandNamedVasFile_LoadsTheSystem()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    await store.Save(system, temp.Places, new[] { ItemRef.TheSystem }, Array.Empty<ItemRef>());
    File.Move(temp.PathOf("shop.vas"), temp.PathOf("my-system.vas"));

    // When
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    Assert.Equal(ShopId, loaded.Id);
  }

  [Fact]
  public async Task Load_FolderWithOnlySystemJson_ThrowsNoVasFileMessage()
  {
    // Given
    using TempFolder temp = new TempFolder();
    File.WriteAllText(temp.PathOf("system.json"), """{ "formatVersion": 5, "id": "shop", "name": "Shop" }""");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SystemFolderException failure = await Assert.ThrowsAsync<SystemFolderException>(() => store.Load(temp.Places));

    // Then
    Assert.Equal(JsonSystemFolderStore.NoSystemFileMessage, failure.Message);
  }

  [Fact]
  public async Task Load_UnreadableJson_ThrowsWithTheFileName()
  {
    // Given
    using TempFolder temp = new TempFolder();
    File.WriteAllText(temp.PathOf("shop.vas"), "{ this isn't json");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SystemFolderException failure = await Assert.ThrowsAsync<SystemFolderException>(() => store.Load(temp.Places));

    // Then
    Assert.Contains("shop.vas", failure.Message);
  }

  [Fact]
  public async Task Load_ANewerFormatVersion_ThrowsSystemFolderException()
  {
    // Given
    using TempFolder temp = new TempFolder();
    int newerVersion = JsonSystemFolderStore.FormatVersion + 1;
    string json = $$"""{ "formatVersion": {{newerVersion}}, "id": "shop", "name": "Shop" }""";
    File.WriteAllText(temp.PathOf("shop.vas"), json);
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When / Then
    await Assert.ThrowsAsync<SystemFolderException>(() => store.Load(temp.Places));
  }

  [Fact]
  public async Task Save_WritesEachBuildUnitToItsOwnFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId billingId = ItemId.Parse("billing");
    ItemId apiId = ItemId.Parse("api");
    system.AddComponent(billingId, "Billing", null);
    system.AddBuildUnit(billingId, apiId, "Billing API", "Web API", CodePath.Parse("src/Billing.Api/Billing.Api.csproj"));
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    ItemRef[] filesToWrite = { ItemRef.TheSystem, ItemRef.ForComponent(billingId), ItemRef.ForBuildUnit(billingId, apiId) };

    // When
    await store.Save(system, temp.Places, filesToWrite, Array.Empty<ItemRef>());

    // Then
    string text = File.ReadAllText(temp.PathOf(Path.Combine("build-units", "billing.api.json")));
    using JsonDocument json = JsonDocument.Parse(text);
    JsonElement root = json.RootElement;
    Assert.Equal("api", root.GetProperty("id").GetString());
    Assert.Equal("Billing API", root.GetProperty("name").GetString());
    Assert.Equal("Web API", root.GetProperty("description").GetString());
    Assert.Equal("src/Billing.Api/Billing.Api.csproj", root.GetProperty("codePath").GetString());
    Assert.Equal("billing", root.GetProperty("componentId").GetString());
    string componentText = File.ReadAllText(temp.PathOf(Path.Combine("components", "billing.json")));
    Assert.DoesNotContain("api", componentText);
  }

  [Fact]
  public async Task Load_ReadsBuildUnitsBackIntoTheirComponents()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId ordersId = ItemId.Parse("orders");
    ItemId billingId = ItemId.Parse("billing");
    ItemId apiId = ItemId.Parse("api");
    system.AddComponent(ordersId, "Orders", null);
    system.AddComponent(billingId, "Billing", null);
    system.AddBuildUnit(ordersId, apiId, "Orders API", null, CodePath.Parse("src/Orders.Api"));
    system.AddBuildUnit(billingId, apiId, "Billing API", null, null);
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    ItemRef[] filesToWrite =
    {
      ItemRef.TheSystem,
      ItemRef.ForComponent(ordersId),
      ItemRef.ForComponent(billingId),
      ItemRef.ForBuildUnit(ordersId, apiId),
      ItemRef.ForBuildUnit(billingId, apiId),
    };

    await store.Save(system, temp.Places, filesToWrite, Array.Empty<ItemRef>());

    // When
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    Component orders = loaded.Components.Single(component => component.Id == ordersId);
    Component billing = loaded.Components.Single(component => component.Id == billingId);
    BuildUnit ordersApi = Assert.Single(orders.BuildUnits);
    BuildUnit billingApi = Assert.Single(billing.BuildUnits);
    Assert.Equal("Orders API", ordersApi.Name);
    Assert.Equal("src/Orders.Api", ordersApi.CodePath?.Value);
    Assert.Equal("Billing API", billingApi.Name);
    Assert.Null(billingApi.CodePath);
  }

  [Fact]
  public async Task Load_OpensAVersion1FolderWithNoBuildUnits()
  {
    // Given
    using TempFolder temp = new TempFolder();
    File.WriteAllText(temp.PathOf("shop.vas"), """{ "formatVersion": 1, "id": "shop", "name": "Shop" }""");
    Directory.CreateDirectory(temp.PathOf("components"));
    File.WriteAllText(temp.PathOf(Path.Combine("components", "orders.json")), """{ "id": "orders", "name": "Orders", "systemId": "shop" }""");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    Component orders = Assert.Single(loaded.Components);
    Assert.Empty(orders.BuildUnits);
  }

  [Theory]
  [InlineData("billing.api.json", """{ "id": "worker", "name": "Worker", "componentId": "billing" }""")]
  [InlineData("orders.api.json", """{ "id": "api", "name": "API", "componentId": "orders" }""")]
  [InlineData("billing.api.json", """{ "id": "api", "name": "API", "componentId": "billing", "codePath": "../outside" }""")]
  public async Task Load_RefusesABadBuildUnitFile_NamingIt(string fileName, string json)
  {
    // Given
    using TempFolder temp = new TempFolder();
    File.WriteAllText(temp.PathOf("shop.vas"), """{ "formatVersion": 2, "id": "shop", "name": "Shop" }""");
    Directory.CreateDirectory(temp.PathOf("components"));
    File.WriteAllText(temp.PathOf(Path.Combine("components", "billing.json")), """{ "id": "billing", "name": "Billing", "systemId": "shop" }""");
    Directory.CreateDirectory(temp.PathOf("build-units"));
    File.WriteAllText(temp.PathOf(Path.Combine("build-units", fileName)), json);
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SystemFolderException exception = await Assert.ThrowsAsync<SystemFolderException>(() => store.Load(temp.Places));

    // Then
    Assert.Contains(fileName, exception.Message);
  }

  [Fact]
  public async Task SaveThenLoad_KeepsLinksInTheSourceBuildUnitFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId ordersId = ItemId.Parse("orders");
    ItemId webId = ItemId.Parse("web");
    ItemId domainId = ItemId.Parse("domain");
    system.AddComponent(ordersId, "Orders", null);
    system.AddBuildUnit(ordersId, webId, "Web", null, null);
    system.AddBuildUnit(ordersId, domainId, "Domain", null, null);
    Integration link = new Integration(
      LinkEnd.ForBuildUnit(ordersId, webId),
      IntegrationCatalog.PackageManagerId,
      LinkEnd.ForBuildUnit(ordersId, domainId),
      IntegrationCatalog.PackageId,
      IntegrationCatalog.PackageReferenceId);
    system.AddIntegration(link);
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    ItemRef[] filesToWrite =
    {
      ItemRef.TheSystem,
      ItemRef.ForComponent(ordersId),
      ItemRef.ForBuildUnit(ordersId, webId),
      ItemRef.ForBuildUnit(ordersId, domainId),
    };

    // When
    await store.Save(system, temp.Places, filesToWrite, Array.Empty<ItemRef>());
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    Assert.Equal(link, Assert.Single(loaded.Integrations));
    using JsonDocument web = JsonDocument.Parse(File.ReadAllText(temp.PathOf(Path.Combine("build-units", "orders.web.json"))));
    JsonElement saved = Assert.Single(web.RootElement.GetProperty("integrations").EnumerateArray());
    Assert.Equal("package-manager", saved.GetProperty("sourcePoint").GetString());
    Assert.Equal("orders", saved.GetProperty("targetComponentId").GetString());
    Assert.Equal("domain", saved.GetProperty("targetBuildUnitId").GetString());
    Assert.Equal("package", saved.GetProperty("targetPoint").GetString());
    Assert.Equal("package-reference", saved.GetProperty("pattern").GetString());
  }

  [Fact]
  public async Task Load_Version2FolderWithNoIntegrations_Opens()
  {
    // Given
    using TempFolder temp = new TempFolder();
    WriteOrdersWithWebAndDomain(temp, 2, """{ "id": "web", "name": "Web", "componentId": "orders" }""");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    Assert.Equal(2, loaded.Components[0].BuildUnits.Count);
    Assert.Empty(loaded.Integrations);
  }

  [Fact]
  public async Task Load_LinkWithBadId_ThrowsNamingTheFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string web = """{ "id": "web", "name": "Web", "componentId": "orders", "integrations": [ { "sourcePoint": "package-manager", "targetComponentId": "orders", "targetBuildUnitId": "Not An Id", "targetPoint": "package", "pattern": "package-reference" } ] }""";
    WriteOrdersWithWebAndDomain(temp, 3, web);
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SystemFolderException failure = await Assert.ThrowsAsync<SystemFolderException>(() => store.Load(temp.Places));

    // Then
    Assert.Contains("orders.web.json", failure.Message);
  }

  [Fact]
  public async Task Load_LinkToAnUnknownPoint_ThrowsSystemFolderException()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string web = """{ "id": "web", "name": "Web", "componentId": "orders", "integrations": [ { "sourcePoint": "package-manager", "targetComponentId": "orders", "targetBuildUnitId": "domain", "targetPoint": "no-such-point", "pattern": "package-reference" } ] }""";
    WriteOrdersWithWebAndDomain(temp, 3, web);
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SystemFolderException failure = await Assert.ThrowsAsync<SystemFolderException>(() => store.Load(temp.Places));

    // Then
    Assert.Contains("no-such-point", failure.Message);
  }

  [Fact]
  public async Task Save_AnExternalSystem_WritesItsFileWithItsOwnerAndOutgoingLinks()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = NewShopWithPaymentsAndEmail();
    system.AddIntegration(CallsOutTo(LinkEnd.ForExternalSystem(PaymentsId), LinkEnd.ForSystem(ShopId)));
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    await store.Save(system, temp.Places, new[] { ItemRef.ForExternalSystem(PaymentsId) }, Array.Empty<ItemRef>());

    // Then
    using JsonDocument json = JsonDocument.Parse(File.ReadAllText(temp.PathOf(Path.Combine("external-systems", "payments.json"))));
    JsonElement root = json.RootElement;
    Assert.Equal("payments", root.GetProperty("id").GetString());
    Assert.Equal("Payments", root.GetProperty("name").GetString());
    Assert.Equal("Takes cards", root.GetProperty("description").GetString());
    Assert.Equal("shop", root.GetProperty("systemId").GetString());
    JsonElement saved = Assert.Single(root.GetProperty("integrations").EnumerateArray());
    Assert.Equal("system-dependency", saved.GetProperty("sourcePoint").GetString());
    Assert.Equal("shop", saved.GetProperty("targetSystem").GetString());
    Assert.Equal("system-dependency-target", saved.GetProperty("targetPoint").GetString());
    Assert.Equal("calls-out-to", saved.GetProperty("pattern").GetString());
  }

  [Fact]
  public async Task Save_TheSystemFile_ListsTheOpenSystemsOutgoingLinks_AtTheCurrentFormatVersion()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = NewShopWithPaymentsAndEmail();
    system.AddIntegration(CallsOutTo(LinkEnd.ForSystem(ShopId), LinkEnd.ForExternalSystem(PaymentsId)));
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    await store.Save(system, temp.Places, new[] { ItemRef.TheSystem }, Array.Empty<ItemRef>());

    // Then
    using JsonDocument json = JsonDocument.Parse(File.ReadAllText(temp.PathOf("shop.vas")));
    JsonElement root = json.RootElement;
    Assert.Equal(JsonSystemFolderStore.FormatVersion, root.GetProperty("formatVersion").GetInt32());
    JsonElement saved = Assert.Single(root.GetProperty("integrations").EnumerateArray());
    Assert.Equal("payments", saved.GetProperty("targetSystem").GetString());
  }

  [Fact]
  public async Task Load_AfterSave_RoundTripsExternalSystemsAndLinksBetweenSystems()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = NewShopWithPaymentsAndEmail();
    Integration shopToPayments = CallsOutTo(LinkEnd.ForSystem(ShopId), LinkEnd.ForExternalSystem(PaymentsId));
    Integration paymentsToEmail = CallsOutTo(LinkEnd.ForExternalSystem(PaymentsId), LinkEnd.ForExternalSystem(EmailId));
    Integration emailToShop = CallsOutTo(LinkEnd.ForExternalSystem(EmailId), LinkEnd.ForSystem(ShopId));
    system.AddIntegration(shopToPayments);
    system.AddIntegration(paymentsToEmail);
    system.AddIntegration(emailToShop);
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    ItemRef[] filesToWrite = { ItemRef.TheSystem, ItemRef.ForExternalSystem(PaymentsId), ItemRef.ForExternalSystem(EmailId) };

    // When
    await store.Save(system, temp.Places, filesToWrite, Array.Empty<ItemRef>());
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    Assert.Equal(new[] { EmailId, PaymentsId }, loaded.ExternalSystems.Select(external => external.Id).OrderBy(id => id.Value));
    ExternalSystem payments = loaded.ExternalSystems.Single(external => external.Id == PaymentsId);
    Assert.Equal("Payments", payments.Name);
    Assert.Equal("Takes cards", payments.Description);
    Assert.Equal(3, loaded.Integrations.Count);
    Assert.Contains(shopToPayments, loaded.Integrations);
    Assert.Contains(paymentsToEmail, loaded.Integrations);
    Assert.Contains(emailToShop, loaded.Integrations);
  }

  [Fact]
  public async Task Load_AVersionThreeFolder_OpensWithNoExternalSystems()
  {
    // Given
    using TempFolder temp = new TempFolder();
    WriteOrdersWithWebAndDomain(temp, 3, """{ "id": "web", "name": "Web", "componentId": "orders" }""");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    Assert.Empty(loaded.ExternalSystems);
    Assert.Equal(2, loaded.Components[0].BuildUnits.Count);
  }

  [Fact]
  public async Task Load_AnExternalSystemFileOwnedByAnotherSystem_ThrowsNamingTheFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    WriteShop(temp, """[]""");
    WriteExternalSystem(temp, "payments", """{ "id": "payments", "name": "Payments", "systemId": "store" }""");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SystemFolderException failure = await Assert.ThrowsAsync<SystemFolderException>(() => store.Load(temp.Places));

    // Then
    Assert.Contains("payments.json", failure.Message);
  }

  [Fact]
  public async Task Load_ALinkToASystemThatIsntThere_ThrowsNamingTheFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    WriteShop(temp, """[ { "sourcePoint": "system-dependency", "targetSystem": "bank", "targetPoint": "system-dependency-target", "pattern": "calls-out-to" } ]""");
    WriteExternalSystem(temp, "payments", """{ "id": "payments", "name": "Payments", "systemId": "shop" }""");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SystemFolderException failure = await Assert.ThrowsAsync<SystemFolderException>(() => store.Load(temp.Places));

    // Then
    Assert.Contains("shop.vas", failure.Message);
    Assert.Contains("bank", failure.Message);
  }

  private static void WriteShop(TempFolder temp, string integrationsJson)
  {
    File.WriteAllText(temp.PathOf("shop.vas"), $$"""{ "formatVersion": 4, "id": "shop", "name": "Shop", "integrations": {{integrationsJson}} }""");
  }

  private static void WriteExternalSystem(TempFolder temp, string id, string json)
  {
    Directory.CreateDirectory(temp.PathOf("external-systems"));
    File.WriteAllText(temp.PathOf(Path.Combine("external-systems", id + ".json")), json);
  }

  private static SoftwareSystem NewShopWithPaymentsAndEmail()
  {
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);
    system.AddExternalSystem(PaymentsId, "Payments", "Takes cards");
    system.AddExternalSystem(EmailId, "Email", null);
    return system;
  }

  private static Integration CallsOutTo(LinkEnd source, LinkEnd target)
  {
    return new Integration(
      source,
      IntegrationCatalog.SystemDependencyId,
      target,
      IntegrationCatalog.SystemDependencyTargetId,
      IntegrationCatalog.CallsOutToId);
  }

  private static void WriteOrdersWithWebAndDomain(TempFolder temp, int formatVersion, string webJson)
  {
    File.WriteAllText(temp.PathOf("shop.vas"), $$"""{ "formatVersion": {{formatVersion}}, "id": "shop", "name": "Shop" }""");
    Directory.CreateDirectory(temp.PathOf("components"));
    File.WriteAllText(temp.PathOf(Path.Combine("components", "orders.json")), """{ "id": "orders", "name": "Orders", "systemId": "shop" }""");
    Directory.CreateDirectory(temp.PathOf("build-units"));
    File.WriteAllText(temp.PathOf(Path.Combine("build-units", "orders.web.json")), webJson);
    File.WriteAllText(temp.PathOf(Path.Combine("build-units", "orders.domain.json")), """{ "id": "domain", "name": "Domain", "componentId": "orders" }""");
  }

  [Fact]
  public async Task Save_ThenLoad_KeepsBuildUnitLanguageAdapter()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);
    ItemId ordersId = ItemId.Parse("orders");
    ItemId apiId = ItemId.Parse("api");
    ItemId workerId = ItemId.Parse("worker");
    ItemId csharp = ItemId.Parse("csharp");
    system.AddComponent(ordersId, "Orders", null);
    system.AddBuildUnit(ordersId, apiId, "Orders API", null, null, csharp);
    system.AddBuildUnit(ordersId, workerId, "Orders worker", null, null);
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    ItemRef[] filesToWrite =
    {
      ItemRef.TheSystem,
      ItemRef.ForComponent(ordersId),
      ItemRef.ForBuildUnit(ordersId, apiId),
      ItemRef.ForBuildUnit(ordersId, workerId),
    };

    await store.Save(system, temp.Places, filesToWrite, Array.Empty<ItemRef>());

    // When
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    IReadOnlyList<BuildUnit> buildUnits = loaded.Components[0].BuildUnits;
    Assert.Equal(csharp, buildUnits.Single(buildUnit => buildUnit.Id == apiId).LanguageAdapterId);
    Assert.Null(buildUnits.Single(buildUnit => buildUnit.Id == workerId).LanguageAdapterId);
  }

  [Fact]
  public async Task Save_GeneratedBuildUnit_WritesCodeFile_LoadReadsIt()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = ShopWithOrdersApiAndCore();
    DateTimeOffset generatedAt = new DateTimeOffset(2026, 11, 29, 10, 0, 0, TimeSpan.Zero);
    CodeNode space = new CodeNode(CodeKey.Parse("N:Orders"), CodeNodeKind.Namespace, "«namespace»", "Orders", null, null);
    CodeNode file = new CodeNode(CodeKey.Parse("file:Service.cs"), CodeNodeKind.File, "«file»", "Service.cs", null, null);
    CodeNode service = new CodeNode(CodeKey.Parse("T:Orders.Service"), CodeNodeKind.Type, "«class»", "Service", space.Key, file.Key);
    CodeNode save = new CodeNode(CodeKey.Parse("M:Orders.Service.Save"), CodeNodeKind.Member, "«method»", "Save()", service.Key, service.Key);
    Integration call = CallTo(save, CodeOwner.ForBuildUnit(OrdersId, CoreId), "M:Core.Store.Write");
    system.SetBuildUnitCode(OrdersId, ApiId, new BuildUnitCode(generatedAt, null, new[] { space, file, service, save }, new[] { call }));
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    await store.Save(system, temp.Places, AllFilesOf(system).Append(ItemRef.ForBuildUnitCode(OrdersId, ApiId)).ToList(), Array.Empty<ItemRef>());
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    Assert.True(File.Exists(temp.PathOf(Path.Combine("code", "orders.api.json"))));
    BuildUnitCode code = loaded.Components[0].BuildUnits.Single(buildUnit => buildUnit.Id == ApiId).Code!;
    Assert.Equal(generatedAt, code.LastGeneratedAt);
    Assert.Null(code.CodeProblem);
    CodeNode loadedService = code.Nodes.Single(node => node.Key == service.Key);
    Assert.Equal(CodeNodeKind.Type, loadedService.Kind);
    Assert.Equal("«class»", loadedService.KindLabel);
    Assert.Equal(space.Key, loadedService.NamespaceParent);
    Assert.Equal(file.Key, loadedService.FolderParent);
    Assert.Equal(call, Assert.Single(code.Links));
    Assert.Null(loaded.Components[0].BuildUnits.Single(buildUnit => buildUnit.Id == CoreId).Code);
  }

  [Fact]
  public async Task SaveThenLoad_KeepsEachCodeNodesFileAndLine()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = ShopWithOrdersApiAndCore();
    DateTimeOffset generatedAt = new DateTimeOffset(2026, 11, 29, 10, 0, 0, TimeSpan.Zero);
    CodeSpot spot = new CodeSpot(CodePath.Parse("src/Orders.Api/Service.cs"), 7);
    CodeNode service = new CodeNode(CodeKey.Parse("T:Orders.Service"), CodeNodeKind.Type, "«class»", "Service", null, null, spot);
    system.SetBuildUnitCode(OrdersId, ApiId, new BuildUnitCode(generatedAt, null, new[] { service }, Array.Empty<Integration>()));
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    await store.Save(system, temp.Places, AllFilesOf(system).Append(ItemRef.ForBuildUnitCode(OrdersId, ApiId)).ToList(), Array.Empty<ItemRef>());
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    BuildUnitCode code = loaded.Components[0].BuildUnits.Single(buildUnit => buildUnit.Id == ApiId).Code!;
    Assert.Equal(spot, Assert.Single(code.Nodes).Spot);
  }

  [Fact]
  public async Task SaveThenLoad_KeepsEachMembersDetails()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = ShopWithOrdersApiAndCore();
    DateTimeOffset generatedAt = new DateTimeOffset(2026, 11, 29, 10, 0, 0, TimeSpan.Zero);
    CodeKey serviceKey = CodeKey.Parse("T:Orders.Service");
    Dictionary<string, string> details = new Dictionary<string, string> { ["parameters"] = "int amount\nstring note", ["returnType"] = "bool" };
    CodeNode service = new CodeNode(serviceKey, CodeNodeKind.Type, "«class»", "Service", null, null);
    CodeNode pay = new CodeNode(CodeKey.Parse("M:Orders.Service.Pay(System.Int32,System.String)"), CodeNodeKind.Member, "«method»", "Pay(int, string)", serviceKey, serviceKey, details: details);
    system.SetBuildUnitCode(OrdersId, ApiId, new BuildUnitCode(generatedAt, null, new[] { service, pay }, Array.Empty<Integration>()));
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    await store.Save(system, temp.Places, AllFilesOf(system).Append(ItemRef.ForBuildUnitCode(OrdersId, ApiId)).ToList(), Array.Empty<ItemRef>());
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    BuildUnitCode code = loaded.Components[0].BuildUnits.Single(buildUnit => buildUnit.Id == ApiId).Code!;
    Assert.Equal(details, code.Nodes.Single(node => node.Key == pay.Key).Details);
  }

  [Fact]
  public async Task Save_CodeNodeWithNoDetails_WritesNoDetails()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = ShopWithOrdersApiAndCore();
    DateTimeOffset generatedAt = new DateTimeOffset(2026, 11, 29, 10, 0, 0, TimeSpan.Zero);
    CodeNode service = new CodeNode(CodeKey.Parse("T:Orders.Service"), CodeNodeKind.Type, "«class»", "Service", null, null);
    system.SetBuildUnitCode(OrdersId, ApiId, new BuildUnitCode(generatedAt, null, new[] { service }, Array.Empty<Integration>()));
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    await store.Save(system, temp.Places, AllFilesOf(system).Append(ItemRef.ForBuildUnitCode(OrdersId, ApiId)).ToList(), Array.Empty<ItemRef>());

    // Then
    JsonNode codeFile = JsonNode.Parse(File.ReadAllText(temp.PathOf(Path.Combine("code", "orders.api.json"))))!;
    JsonObject savedNode = codeFile["nodes"]!.AsArray().Single()!.AsObject();
    Assert.False(savedNode.ContainsKey("details"));
  }

  [Fact]
  public async Task Load_CodeFileWrittenWithoutFileAndLine_LoadsNodesWithNoSpot()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = ShopWithOrdersApiAndCore();
    DateTimeOffset generatedAt = new DateTimeOffset(2026, 11, 29, 10, 0, 0, TimeSpan.Zero);
    CodeNode service = new CodeNode(CodeKey.Parse("T:Orders.Service"), CodeNodeKind.Type, "«class»", "Service", null, null);
    system.SetBuildUnitCode(OrdersId, ApiId, new BuildUnitCode(generatedAt, null, new[] { service }, Array.Empty<Integration>()));
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    await store.Save(system, temp.Places, AllFilesOf(system).Append(ItemRef.ForBuildUnitCode(OrdersId, ApiId)).ToList(), Array.Empty<ItemRef>());
    string codeFilePath = temp.PathOf(Path.Combine("code", "orders.api.json"));
    JsonNode codeFile = JsonNode.Parse(File.ReadAllText(codeFilePath))!;
    foreach (JsonNode? node in codeFile["nodes"]!.AsArray())
    {
      node!.AsObject().Remove("file");
      node.AsObject().Remove("line");
    }

    File.WriteAllText(codeFilePath, codeFile.ToJsonString());

    // When
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    BuildUnitCode code = loaded.Components[0].BuildUnits.Single(buildUnit => buildUnit.Id == ApiId).Code!;
    Assert.Null(Assert.Single(code.Nodes).Spot);
  }

  [Fact]
  public async Task Save_MemberWithFlow_LoadsTheSameFlowBack()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = ShopWithOrdersApiAndCore();
    CodeOwner api = CodeOwner.ForBuildUnit(OrdersId, ApiId);
    CodeNode service = new CodeNode(CodeKey.Parse("T:Orders.Service"), CodeNodeKind.Type, "«class»", "Service", null, null);
    CodeNode load = new CodeNode(CodeKey.Parse("M:Orders.Service.Load"), CodeNodeKind.Member, "«method»", "Load", service.Key, service.Key);
    LinkEnd loadEnd = LinkEnd.ForCode(ItemKind.Member, api, load.Key);
    FlowStep exit = new FlowStep("1.0.0", FlowNodeKind.Exit, null, "return", null, 12);
    FlowStep decision = new FlowStep(
      "1",
      FlowNodeKind.Decision,
      null,
      "ok",
      null,
      11,
      new[] { new FlowBranch("ok", new[] { exit }), new FlowBranch("else", Array.Empty<FlowStep>()) });
    FlowStep lambda = new FlowStep(
      "2",
      FlowNodeKind.InnerFunction,
      null,
      null,
      "Place › lambda 1",
      13,
      new[] { new FlowBranch(null, new[] { FlowStep.ForMemberUse("2.0.0", loadEnd, 13) }) });
    MethodFlow flow = new MethodFlow(new[] { FlowStep.ForMemberUse("0", loadEnd, 10), decision, lambda });
    CodeNode place = new CodeNode(CodeKey.Parse("M:Orders.Service.Place"), CodeNodeKind.Member, "«method»", "Place", service.Key, service.Key, flow: flow);
    DateTimeOffset generatedAt = new DateTimeOffset(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);
    system.SetBuildUnitCode(OrdersId, ApiId, new BuildUnitCode(generatedAt, null, new[] { service, load, place }, Array.Empty<Integration>(), true));
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    await store.Save(system, temp.Places, AllFilesOf(system).Append(ItemRef.ForBuildUnitCode(OrdersId, ApiId)).ToList(), Array.Empty<ItemRef>());
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    MethodFlow? loadedFlow = loaded.FlowOf(api, place.Key);
    Assert.NotNull(loadedFlow);
    Assert.Equal(new[] { "0", "1", "2" }, loadedFlow.Steps.Select(step => step.Key));
    Assert.Equal(loadEnd, loadedFlow.Steps[0].Uses);
    Assert.Equal(10, loadedFlow.Steps[0].Line);
    Assert.Equal(new[] { "ok", "else" }, loadedFlow.Steps[1].Branches.Select(branch => branch.Label));
    Assert.Equal("return", loadedFlow.Steps[1].Branches[0].Steps[0].Text);
    Assert.Equal("Place › lambda 1", loadedFlow.Steps[2].Name);
    Assert.Null(Assert.Single(loadedFlow.Steps[2].Branches).Label);
    Assert.Equal(loadEnd, loadedFlow.Steps[2].Branches[0].Steps[0].Uses);
    Assert.Null(loaded.FlowOf(api, load.Key));
    Assert.True(loaded.Components[0].BuildUnits.Single(buildUnit => buildUnit.Id == ApiId).Code!.HasFlows);
  }

  [Fact]
  public async Task Load_CodeFileWithoutHasFlowFiles_HasFlowsFalse()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = ShopWithOrdersApiAndCore();
    CodeNode service = new CodeNode(CodeKey.Parse("T:Orders.Service"), CodeNodeKind.Type, "«class»", "Service", null, null);
    DateTimeOffset generatedAt = new DateTimeOffset(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);
    system.SetBuildUnitCode(OrdersId, ApiId, new BuildUnitCode(generatedAt, null, new[] { service }, Array.Empty<Integration>(), true));
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    await store.Save(system, temp.Places, AllFilesOf(system).Append(ItemRef.ForBuildUnitCode(OrdersId, ApiId)).ToList(), Array.Empty<ItemRef>());
    string codeFilePath = temp.PathOf(Path.Combine("code", "orders.api.json"));
    JsonNode codeFile = JsonNode.Parse(File.ReadAllText(codeFilePath))!;
    codeFile.AsObject().Remove("hasFlowFiles");
    File.WriteAllText(codeFilePath, codeFile.ToJsonString());

    // When
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    Assert.False(loaded.Components[0].BuildUnits.Single(buildUnit => buildUnit.Id == ApiId).Code!.HasFlows);
  }

  [Fact]
  public async Task Save_CodeProblem_RoundTrips()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = ShopWithOrdersApiAndCore();
    system.SetBuildUnitCodeProblem(OrdersId, ApiId, "Not restored.");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    await store.Save(system, temp.Places, AllFilesOf(system).Append(ItemRef.ForBuildUnitCode(OrdersId, ApiId)).ToList(), Array.Empty<ItemRef>());
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    BuildUnitCode code = loaded.Components[0].BuildUnits.Single(buildUnit => buildUnit.Id == ApiId).Code!;
    Assert.Equal("Not restored.", code.CodeProblem);
    Assert.Null(code.LastGeneratedAt);
  }

  [Fact]
  public async Task Save_ExternalPackage_WritesPackageFile_LoadReadsIt()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = ShopWithOrdersApiAndCore();
    CodeNode space = new CodeNode(CodeKey.Parse("N:Newtonsoft.Json"), CodeNodeKind.Namespace, "«namespace»", "Json", null, null);
    CodeNode convert = new CodeNode(CodeKey.Parse("T:Newtonsoft.Json.JsonConvert"), CodeNodeKind.Type, "«static class»", "JsonConvert", space.Key, null);
    ExternalPackage package = new ExternalPackage("Newtonsoft.Json", "13.0.3", false, new[] { space, convert });
    system.SetExternalPackages(new[] { package });
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    await store.Save(system, temp.Places, AllFilesOf(system).Append(ItemRef.ForExternalPackage(package.Key)).ToList(), Array.Empty<ItemRef>());
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    Assert.True(File.Exists(temp.PathOf(Path.Combine("external-packages", "newtonsoft.json@13.0.3.json"))));
    ExternalPackage loadedPackage = Assert.Single(loaded.ExternalPackages);
    Assert.Equal("Newtonsoft.Json", loadedPackage.Name);
    Assert.Equal("13.0.3", loadedPackage.Version);
    Assert.False(loadedPackage.IsPlatform);
    Assert.Equal(new[] { space.Key, convert.Key }, loadedPackage.Nodes.Select(node => node.Key));
  }

  [Fact]
  public async Task Save_ScopedPackage_WritesOneFileWithThePlusForTheSlash_LoadReadsIt()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = ShopWithOrdersApiAndCore();
    CodeNode module = new CodeNode(CodeKey.Parse("module:@tanstack/react-query"), CodeNodeKind.Type, "«module»", "@tanstack/react-query", null, null);
    ExternalPackage package = new ExternalPackage("@tanstack/react-query", "5.101.0", false, new[] { module });
    system.SetExternalPackages(new[] { package });
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    await store.Save(system, temp.Places, AllFilesOf(system).Append(ItemRef.ForExternalPackage(package.Key)).ToList(), Array.Empty<ItemRef>());
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    Assert.Equal(new[] { "@tanstack+react-query@5.101.0.json" }, Directory.EnumerateFileSystemEntries(temp.PathOf("external-packages")).Select(Path.GetFileName));
    ExternalPackage loadedPackage = Assert.Single(loaded.ExternalPackages);
    Assert.Equal(("@tanstack/react-query", "5.101.0"), (loadedPackage.Name, loadedPackage.Version));
    Assert.Equal(new[] { module.Key }, loadedPackage.Nodes.Select(node => node.Key));
  }

  [Fact]
  public async Task Save_DeletesUnusedScopedPackageFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = ShopWithOrdersApiAndCore();
    ExternalPackage package = new ExternalPackage("@tanstack/react-query", "5.101.0", false, Array.Empty<CodeNode>());
    system.SetExternalPackages(new[] { package });
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    await store.Save(system, temp.Places, AllFilesOf(system).Append(ItemRef.ForExternalPackage(package.Key)).ToList(), Array.Empty<ItemRef>());
    system.SetExternalPackages(Array.Empty<ExternalPackage>());

    // When
    await store.Save(system, temp.Places, Array.Empty<ItemRef>(), new[] { ItemRef.ForExternalPackage(package.Key) });

    // Then
    Assert.Empty(Directory.EnumerateFileSystemEntries(temp.PathOf("external-packages")));
  }

  [Fact]
  public async Task Save_DeletesUnusedPackageFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = ShopWithOrdersApiAndCore();
    ExternalPackage package = new ExternalPackage("Newtonsoft.Json", "13.0.3", false, Array.Empty<CodeNode>());
    system.SetExternalPackages(new[] { package });
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    await store.Save(system, temp.Places, AllFilesOf(system).Append(ItemRef.ForExternalPackage(package.Key)).ToList(), Array.Empty<ItemRef>());
    system.SetExternalPackages(Array.Empty<ExternalPackage>());

    // When
    await store.Save(system, temp.Places, Array.Empty<ItemRef>(), new[] { ItemRef.ForExternalPackage(package.Key) });

    // Then
    Assert.Empty(Directory.EnumerateFiles(temp.PathOf("external-packages")));
  }

  [Fact]
  public async Task Save_WritesFormatVersion12()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = ShopWithOrdersApiAndCore();
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    await store.Save(system, temp.Places, new[] { ItemRef.TheSystem }, Array.Empty<ItemRef>());

    // Then
    using JsonDocument json = JsonDocument.Parse(File.ReadAllText(temp.PathOf("shop.vas")));
    Assert.Equal(12, json.RootElement.GetProperty("formatVersion").GetInt32());
  }

  [Fact]
  public async Task Save_FromCodeLinkToOtherComponent_RoundTrips()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = ShopWithOrdersApiAndCore();
    ItemId billingId = ItemId.Parse("billing");
    ItemId sharedId = ItemId.Parse("shared");
    system.AddComponent(billingId, "Billing", null);
    system.AddBuildUnit(billingId, sharedId, "Shared", null, null);
    system.ReplaceCodeSourceReferences(LinkEnd.ForBuildUnit(OrdersId, ApiId), new[] { LinkEnd.ForBuildUnit(billingId, sharedId) });
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    await store.Save(system, temp.Places, AllFilesOf(system), Array.Empty<ItemRef>());
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    Integration link = Assert.Single(loaded.Integrations);
    Assert.True(link.IsFromCode);
    Assert.Equal(LinkEnd.ForBuildUnit(billingId, sharedId), link.Target);
  }

  [Fact]
  public async Task Save_HandMadeLinkToOtherComponent_RoundTrips()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = ShopWithOrdersApiAndCore();
    ItemId billingId = ItemId.Parse("billing");
    ItemId sharedId = ItemId.Parse("shared");
    system.AddComponent(billingId, "Billing", null);
    system.AddBuildUnit(billingId, sharedId, "Shared", null, null);
    LinkEnd source = LinkEnd.ForBuildUnit(OrdersId, ApiId);
    LinkEnd target = LinkEnd.ForBuildUnit(billingId, sharedId);
    Integration handMade = new Integration(
      source,
      IntegrationCatalog.PackageManagerId,
      target,
      IntegrationCatalog.PackageId,
      IntegrationCatalog.PackageReferenceId);
    system.AddIntegration(handMade);
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    await store.Save(system, temp.Places, AllFilesOf(system), Array.Empty<ItemRef>());
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    Integration link = Assert.Single(loaded.Integrations);
    Assert.False(link.IsFromCode);
    Assert.Equal(target, link.Target);
  }

  [Fact]
  public async Task Load_CodeFileForMissingBuildUnit_ThrowsNamingTheFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    WriteOrdersWithWebAndDomain(temp, 5, """{ "id": "web", "name": "Web", "componentId": "orders" }""");
    Directory.CreateDirectory(temp.PathOf("code"));
    File.WriteAllText(temp.PathOf(Path.Combine("code", "orders.gone.json")), """{ "componentId": "orders", "buildUnitId": "gone", "nodes": [], "links": [] }""");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SystemFolderException exception = await Assert.ThrowsAsync<SystemFolderException>(() => store.Load(temp.Places));

    // Then
    Assert.Contains("orders.gone.json", exception.Message);
  }

  [Fact]
  public async Task Load_PackageFileNameDoesNotMatch_ThrowsNamingTheFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    WriteOrdersWithWebAndDomain(temp, 5, """{ "id": "web", "name": "Web", "componentId": "orders" }""");
    Directory.CreateDirectory(temp.PathOf("external-packages"));
    File.WriteAllText(temp.PathOf(Path.Combine("external-packages", "other@1.0.0.json")), """{ "name": "Newtonsoft.Json", "version": "13.0.3", "isPlatform": false, "nodes": [] }""");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SystemFolderException exception = await Assert.ThrowsAsync<SystemFolderException>(() => store.Load(temp.Places));

    // Then
    Assert.Contains("other@1.0.0.json", exception.Message);
  }

  [Fact]
  public async Task Load_Version4Folder_OpensWithNoCode()
  {
    // Given
    using TempFolder temp = new TempFolder();
    WriteOrdersWithWebAndDomain(temp, 4, """{ "id": "web", "name": "Web", "componentId": "orders" }""");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    Assert.All(loaded.Components[0].BuildUnits, buildUnit => Assert.Null(buildUnit.Code));
    Assert.Empty(loaded.ExternalPackages);
  }

  private static SoftwareSystem ShopWithOrdersApiAndCore()
  {
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, ApiId, "Orders API", null, null);
    system.AddBuildUnit(OrdersId, CoreId, "Orders Core", null, null);
    return system;
  }

  private static List<ItemRef> AllFilesOf(SoftwareSystem system)
  {
    List<ItemRef> files = new List<ItemRef> { ItemRef.TheSystem };
    foreach (Component component in system.Components)
    {
      files.Add(ItemRef.ForComponent(component.Id));
      files.AddRange(component.BuildUnits.Select(buildUnit => ItemRef.ForBuildUnit(component.Id, buildUnit.Id)));
    }

    return files;
  }

  private static Integration CallTo(CodeNode source, CodeOwner targetOwner, string targetKey)
  {
    LinkEnd sourceEnd = LinkEnd.ForCode(ItemKind.Member, CodeOwner.ForBuildUnit(OrdersId, ApiId), source.Key);
    LinkEnd targetEnd = LinkEnd.ForCode(ItemKind.Member, targetOwner, CodeKey.Parse(targetKey));
    return new Integration(sourceEnd, IntegrationCatalog.ReferenceId, targetEnd, IntegrationCatalog.TargetId, IntegrationCatalog.CallsId);
  }

  [Fact]
  public async Task Save_DoesNotWriteCodeGrouping()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    await store.Save(system, temp.Places, new[] { ItemRef.TheSystem }, Array.Empty<ItemRef>());

    // Then
    using JsonDocument json = JsonDocument.Parse(File.ReadAllText(temp.PathOf("shop.vas")));
    Assert.False(json.RootElement.TryGetProperty("codeGrouping", out _));
  }

  [Fact]
  public async Task Load_FileWithCodeGrouping_OpensAndIgnoresIt()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    await store.Save(system, temp.Places, new[] { ItemRef.TheSystem }, Array.Empty<ItemRef>());
    string systemFilePath = temp.PathOf("shop.vas");
    string json = File.ReadAllText(systemFilePath);
    JsonObject file = JsonNode.Parse(json)!.AsObject();
    file["codeGrouping"] = "folder";
    string groupedJson = file.ToJsonString();
    File.WriteAllText(systemFilePath, groupedJson);

    // When
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    Assert.Equal("Shop", loaded.Name);
  }

  [Fact]
  public async Task Save_ThenLoad_KeepsPackageGroupsWithTheirPackagesAndHome()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = ShopWithOrdersApiAndCore();
    ExternalPackage serilog = new ExternalPackage("Serilog", "3.1.0", false, Array.Empty<CodeNode>());
    ExternalPackage nlog = new ExternalPackage("NLog", "5.2.0", false, Array.Empty<CodeNode>());
    system.SetExternalPackages(new[] { serilog, nlog });
    ItemId loggingId = ItemId.Parse("logging");
    MapLevelKey home = MapLevelKey.ForBox(CodeOwner.ForBuildUnit(OrdersId, ApiId), CodeKey.Parse("N:Shop"));
    system.AddPackageGroup(loggingId, "Logging", "Log writers", new[] { "Serilog", "NLog" }, home);
    List<ItemRef> files = AllFilesOf(system);
    files.Add(ItemRef.ForExternalPackage(serilog.Key));
    files.Add(ItemRef.ForExternalPackage(nlog.Key));
    files.Add(ItemRef.ForPackageGroup(loggingId));
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    await store.Save(system, temp.Places, files, Array.Empty<ItemRef>());
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    Assert.True(File.Exists(temp.PathOf(Path.Combine("package-groups", "logging.json"))));
    PackageGroup group = Assert.Single(loaded.PackageGroups);
    Assert.Equal(loggingId, group.Id);
    Assert.Equal("Logging", group.Name);
    Assert.Equal("Log writers", group.Description);
    Assert.Equal(new[] { "Serilog", "NLog" }, group.PackageNames);
    Assert.Equal(home, group.Home);
    using JsonDocument json = JsonDocument.Parse(File.ReadAllText(temp.PathOf("shop.vas")));
    Assert.Equal(JsonSystemFolderStore.FormatVersion, json.RootElement.GetProperty("formatVersion").GetInt32());
  }

  [Fact]
  public async Task Load_AFormat6Folder_OpensWithNoGroups()
  {
    // Given
    using TempFolder temp = new TempFolder();
    WriteOrdersWithWebAndDomain(temp, 6, """{ "id": "web", "name": "Web", "componentId": "orders" }""");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    Assert.Empty(loaded.PackageGroups);
  }

  [Fact]
  public async Task Load_AGroupFileWhoseNameDoesNotMatchItsId_ThrowsNamingTheFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    WriteOrdersWithWebAndDomain(temp, 7, """{ "id": "web", "name": "Web", "componentId": "orders" }""");
    Directory.CreateDirectory(temp.PathOf("package-groups"));
    File.WriteAllText(temp.PathOf(Path.Combine("package-groups", "other.json")), """{ "id": "logging", "name": "Logging", "packages": [] }""");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SystemFolderException exception = await Assert.ThrowsAsync<SystemFolderException>(() => store.Load(temp.Places));

    // Then
    Assert.Contains("other.json", exception.Message);
  }
}
