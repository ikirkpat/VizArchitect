using System.Text.Json;
using VizArchitect.Core.Flows;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.IntegrationTests.Storage;

public class JsonSystemFolderStoreCodeArtifactsTests
{
  private static readonly ItemId ShopId = ItemId.Parse("shop");
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly ItemId LoggingId = ItemId.Parse("logging");
  private static readonly CodeOwner Api = CodeOwner.ForBuildUnit(OrdersId, ApiId);
  private static readonly CodeKey ServiceKey = CodeKey.Parse("T:Orders.Service");
  private static readonly CodeKey PlaceKey = CodeKey.Parse("M:Orders.Service.Place");
  private static readonly DateTimeOffset GeneratedAt = new DateTimeOffset(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);
  private static readonly DateTimeOffset RefreshedAt = new DateTimeOffset(2026, 12, 4, 9, 30, 0, TimeSpan.Zero);
  private static readonly ExternalPackage Serilog = new ExternalPackage("Serilog", "3.1.0", false, Array.Empty<CodeNode>());
  private static readonly string CodeFile = Path.Combine("code", "orders.api.json");
  private static readonly string FlowsFolder = Path.Combine("flows", "orders.api");
  private static readonly string PackageFile = Path.Combine("external-packages", "serilog@3.1.0.json");
  private static readonly string GroupFile = Path.Combine("package-groups", "logging.json");
  private const string CodeArtifactsFileName = "code-artifacts.json";
  private const string SystemFileName = "shop.vas";

  [Fact]
  public async Task Save_ApartPlaces_WritesCodeFlowsPackagesAndGroupsToTheArtifactsFolderOnly()
  {
    // Given
    using TempFolder systemFolder = new TempFolder();
    using TempFolder artifactsFolder = new TempFolder();
    SystemPlaces places = SystemPlaces.Apart(systemFolder.Path, artifactsFolder.Path);
    SoftwareSystem system = ShopWithEveryCodeArtifact();
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    await store.Save(system, places, AllFiles(), Array.Empty<ItemRef>());

    // Then
    Assert.True(File.Exists(artifactsFolder.PathOf(CodeFile)));
    Assert.Single(Directory.GetFiles(artifactsFolder.PathOf(FlowsFolder)));
    Assert.True(File.Exists(artifactsFolder.PathOf(PackageFile)));
    Assert.True(File.Exists(artifactsFolder.PathOf(GroupFile)));
    Assert.False(File.Exists(systemFolder.PathOf(CodeFile)));
    Assert.False(Directory.Exists(systemFolder.PathOf(FlowsFolder)));
    Assert.False(File.Exists(systemFolder.PathOf(PackageFile)));
    Assert.False(File.Exists(systemFolder.PathOf(GroupFile)));
    Assert.True(File.Exists(systemFolder.PathOf(SystemFileName)));
    Assert.True(File.Exists(systemFolder.PathOf(Path.Combine("build-units", "orders.api.json"))));
  }

  [Fact]
  public async Task Save_ApartPlaces_WritesTheLastRefreshToCodeArtifactsJsonAndLeavesItOutOfTheSystemFile()
  {
    // Given
    using TempFolder systemFolder = new TempFolder();
    using TempFolder artifactsFolder = new TempFolder();
    SystemPlaces places = SystemPlaces.Apart(systemFolder.Path, artifactsFolder.Path);
    SoftwareSystem system = ShopWithEveryCodeArtifact();
    system.SetLastRefreshedAt(RefreshedAt);
    List<ItemRef> files = AllFiles();
    files.Add(ItemRef.TheLastRefresh);
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    await store.Save(system, places, files, Array.Empty<ItemRef>());

    // Then
    using JsonDocument artifacts = JsonDocument.Parse(File.ReadAllText(artifactsFolder.PathOf(CodeArtifactsFileName)));
    Assert.Equal(RefreshedAt, artifacts.RootElement.GetProperty("lastRefreshedAt").GetDateTimeOffset());
    Assert.Equal("shop", artifacts.RootElement.GetProperty("systemId").GetString());
    Assert.Equal(JsonSystemFolderStore.FormatVersion, artifacts.RootElement.GetProperty("formatVersion").GetInt32());
    using JsonDocument systemFile = JsonDocument.Parse(File.ReadAllText(systemFolder.PathOf(SystemFileName)));
    Assert.False(systemFile.RootElement.TryGetProperty("lastRefreshedAt", out JsonElement lastRefreshed) && lastRefreshed.ValueKind != JsonValueKind.Null);
  }

  [Fact]
  public async Task Save_SharedPlaces_WritesTheLastRefreshIntoTheSystemFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = ShopWithEveryCodeArtifact();
    system.SetCodeArtifactsStorage(CodeArtifactsStorage.SystemFiles);
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    await store.Save(system, temp.Places, AllFiles(), Array.Empty<ItemRef>());
    system.SetLastRefreshedAt(RefreshedAt);
    ItemRef[] lastRefresh = new[] { ItemRef.TheLastRefresh };

    // When
    await store.Save(system, temp.Places, lastRefresh, Array.Empty<ItemRef>());

    // Then
    using JsonDocument systemFile = JsonDocument.Parse(File.ReadAllText(temp.PathOf(SystemFileName)));
    Assert.Equal(RefreshedAt, systemFile.RootElement.GetProperty("lastRefreshedAt").GetDateTimeOffset());
    Assert.False(File.Exists(temp.PathOf(CodeArtifactsFileName)));
  }

  [Fact]
  public async Task Save_WritesCodeArtifactsAndTheFormatVersionIntoTheSystemFile()
  {
    // Given
    using TempFolder systemFolder = new TempFolder();
    using TempFolder artifactsFolder = new TempFolder();
    SystemPlaces places = SystemPlaces.Apart(systemFolder.Path, artifactsFolder.Path);
    SoftwareSystem system = ShopWithEveryCodeArtifact();
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    await store.Save(system, places, AllFiles(), Array.Empty<ItemRef>());

    // Then
    using JsonDocument systemFile = JsonDocument.Parse(File.ReadAllText(systemFolder.PathOf(SystemFileName)));
    Assert.Equal(JsonSystemFolderStore.FormatVersion, systemFile.RootElement.GetProperty("formatVersion").GetInt32());
    Assert.Equal("machine", systemFile.RootElement.GetProperty("codeArtifacts").GetString());
  }

  [Fact]
  public async Task Load_ApartPlaces_ReadsCodeArtifactsFromTheArtifactsFolderAndIgnoresLeftoversInTheSystemFolder()
  {
    // Given
    using TempFolder systemFolder = new TempFolder();
    using TempFolder artifactsFolder = new TempFolder();
    SoftwareSystem leftover = ShopWithEveryCodeArtifact();
    leftover.SetCodeArtifactsStorage(CodeArtifactsStorage.SystemFiles);
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    await store.Save(leftover, systemFolder.Places, AllFiles(), Array.Empty<ItemRef>());

    SoftwareSystem system = ShopWithEveryCodeArtifact();
    system.SetLastRefreshedAt(RefreshedAt);
    List<ItemRef> files = AllFiles();
    files.Add(ItemRef.TheLastRefresh);
    SystemPlaces places = SystemPlaces.Apart(systemFolder.Path, artifactsFolder.Path);
    await store.Save(system, places, files, Array.Empty<ItemRef>());
    File.Delete(artifactsFolder.PathOf(PackageFile));

    // When
    SoftwareSystem loaded = await store.Load(places);

    // Then
    Assert.Equal(CodeArtifactsStorage.Machine, loaded.CodeArtifactsStorage);
    Assert.Equal(RefreshedAt, loaded.LastRefreshedAt);
    BuildUnit api = loaded.Components.Single().BuildUnits.Single();
    Assert.NotNull(api.Code);
    Assert.NotNull(api.Code!.NodeOf(PlaceKey)!.Flow);
    Assert.Empty(loaded.ExternalPackages);
    Assert.Single(loaded.PackageGroups);
  }

  [Fact]
  public async Task Load_ApartPlacesWithAnEmptyArtifactsFolder_ShowsNothingGeneratedAndNeverRefreshed()
  {
    // Given
    using TempFolder systemFolder = new TempFolder();
    using TempFolder artifactsFolder = new TempFolder();
    SoftwareSystem leftover = ShopWithEveryCodeArtifact();
    leftover.SetLastRefreshedAt(RefreshedAt);
    List<ItemRef> files = AllFiles();
    files.Add(ItemRef.TheLastRefresh);
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    await store.Save(leftover, systemFolder.Places, files, Array.Empty<ItemRef>());
    SystemPlaces places = SystemPlaces.Apart(systemFolder.Path, artifactsFolder.Path);

    // When
    SoftwareSystem loaded = await store.Load(places);

    // Then
    Assert.Null(loaded.Components.Single().BuildUnits.Single().Code);
    Assert.Null(loaded.LastRefreshedAt);
    Assert.Empty(loaded.ExternalPackages);
    Assert.Empty(loaded.PackageGroups);
  }

  [Fact]
  public async Task Load_Version10SystemFile_IsThisSystemsFiles()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string json = "{ \"formatVersion\": 10, \"id\": \"shop\", \"name\": \"Shop\", \"lastRefreshedAt\": \"2026-12-04T09:30:00+00:00\" }";
    File.WriteAllText(temp.PathOf(SystemFileName), json);
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    Assert.Equal(CodeArtifactsStorage.SystemFiles, loaded.CodeArtifactsStorage);
    Assert.Equal(RefreshedAt, loaded.LastRefreshedAt);
  }

  [Fact]
  public async Task StampOf_ApartPlaces_ChangesWhenTheArtifactsFolderChanges()
  {
    // Given
    using TempFolder systemFolder = new TempFolder();
    using TempFolder artifactsFolder = new TempFolder();
    SystemPlaces places = SystemPlaces.Apart(systemFolder.Path, artifactsFolder.Path);
    SoftwareSystem system = ShopWithEveryCodeArtifact();
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    await store.Save(system, places, AllFiles(), Array.Empty<ItemRef>());
    string[] noPlanFiles = Array.Empty<string>();
    FolderStamp before = store.StampOf(places, noPlanFiles);

    // When
    File.Delete(artifactsFolder.PathOf(PackageFile));
    FolderStamp after = store.StampOf(places, noPlanFiles);

    // Then
    Assert.NotEqual(before, after);
  }

  [Fact]
  public async Task CodeArtifactsChoiceIn_ReadsTheIdAndChoiceFromTheSystemFileAlone()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string json = "{ \"formatVersion\": 11, \"id\": \"shop\", \"name\": \"Shop\", \"codeArtifacts\": \"machine\" }";
    File.WriteAllText(temp.PathOf(SystemFileName), json);
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    CodeArtifactsChoice choice = await store.CodeArtifactsChoiceIn(temp.Path);

    // Then
    Assert.Equal(new CodeArtifactsChoice(ItemId.Parse("shop"), CodeArtifactsStorage.Machine), choice);
  }

  [Fact]
  public async Task CodeArtifactsChoiceIn_Version10File_IsThisSystemsFiles()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string json = "{ \"formatVersion\": 10, \"id\": \"shop\", \"name\": \"Shop\" }";
    File.WriteAllText(temp.PathOf(SystemFileName), json);
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    CodeArtifactsChoice choice = await store.CodeArtifactsChoiceIn(temp.Path);

    // Then
    Assert.Equal(CodeArtifactsStorage.SystemFiles, choice.Storage);
  }

  [Fact]
  public async Task CodeArtifactsHeldIn_AMissingOrEmptyFolder_HoldsNothing()
  {
    // Given
    using TempFolder empty = new TempFolder();
    string missing = empty.PathOf("not-there");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    CodeArtifactsHeld inEmpty = await store.CodeArtifactsHeldIn(empty.Path);
    CodeArtifactsHeld inMissing = await store.CodeArtifactsHeldIn(missing);

    // Then
    CodeArtifactsHeld nothing = new CodeArtifactsHeld(false, null);
    Assert.Equal(nothing, inEmpty);
    Assert.Equal(nothing, inMissing);
  }

  [Fact]
  public async Task CodeArtifactsHeldIn_AFolderWithCodeArtifacts_HoldsDataAndNamesItsSystem()
  {
    // Given
    using TempFolder systemFolder = new TempFolder();
    using TempFolder artifactsFolder = new TempFolder();
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    await SaveApart(store, systemFolder, artifactsFolder);

    // When
    CodeArtifactsHeld held = await store.CodeArtifactsHeldIn(artifactsFolder.Path);

    // Then
    Assert.Equal(new CodeArtifactsHeld(true, ShopId), held);
  }

  [Fact]
  public async Task CodeArtifactsSize_AddsUpOnlyTheCodeArtifactFiles()
  {
    // Given
    using TempFolder systemFolder = new TempFolder();
    using TempFolder artifactsFolder = new TempFolder();
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    await SaveApart(store, systemFolder, artifactsFolder);
    File.WriteAllText(artifactsFolder.PathOf("notes.txt"), "not a code artifact");
    long expected = Directory
      .EnumerateFiles(artifactsFolder.Path, "*", SearchOption.AllDirectories)
      .Where(file => Path.GetFileName(file) != "notes.txt")
      .Sum(file => new FileInfo(file).Length);

    // When
    long size = store.CodeArtifactsSize(artifactsFolder.Path);

    // Then
    Assert.True(expected > 0);
    Assert.Equal(expected, size);
  }

  [Fact]
  public async Task MoveCodeArtifacts_MovesEveryKindAndRemovesTheEmptiedFolder()
  {
    // Given
    using TempFolder systemFolder = new TempFolder();
    using TempFolder artifactsFolder = new TempFolder();
    using TempFolder target = new TempFolder();
    string newFolder = target.PathOf("moved");
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    await SaveApart(store, systemFolder, artifactsFolder);

    // When
    store.MoveCodeArtifacts(artifactsFolder.Path, newFolder);

    // Then
    Assert.False(Directory.Exists(artifactsFolder.Path));
    Assert.True(File.Exists(Path.Combine(newFolder, CodeFile)));
    Assert.Single(Directory.GetFiles(Path.Combine(newFolder, FlowsFolder)));
    Assert.True(File.Exists(Path.Combine(newFolder, PackageFile)));
    Assert.True(File.Exists(Path.Combine(newFolder, GroupFile)));
    SystemPlaces moved = SystemPlaces.Apart(systemFolder.Path, newFolder);
    SoftwareSystem loaded = await store.Load(moved);
    Assert.NotNull(loaded.Components.Single().BuildUnits.Single().Code);
  }

  [Fact]
  public async Task MoveCodeArtifacts_IntoTheSystemFolder_LeavesNoCodeArtifactsJson()
  {
    // Given
    using TempFolder systemFolder = new TempFolder();
    using TempFolder artifactsFolder = new TempFolder();
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    await SaveApart(store, systemFolder, artifactsFolder);

    // When
    store.MoveCodeArtifacts(artifactsFolder.Path, systemFolder.Path);

    // Then
    Assert.True(File.Exists(systemFolder.PathOf(CodeFile)));
    Assert.False(File.Exists(systemFolder.PathOf(CodeArtifactsFileName)));
    Assert.False(Directory.Exists(artifactsFolder.Path));
  }

  [Fact]
  public async Task DeleteCodeArtifacts_AFolderApart_RemovesIt()
  {
    // Given
    using TempFolder systemFolder = new TempFolder();
    using TempFolder artifactsFolder = new TempFolder();
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    await SaveApart(store, systemFolder, artifactsFolder);

    // When
    store.DeleteCodeArtifacts(artifactsFolder.Path);

    // Then
    Assert.False(Directory.Exists(artifactsFolder.Path));
    Assert.True(File.Exists(systemFolder.PathOf(SystemFileName)));
  }

  [Fact]
  public async Task DeleteCodeArtifacts_TheSystemFolder_KeepsTheSystemsOwnFiles()
  {
    // Given
    using TempFolder systemFolder = new TempFolder();
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    await store.Save(ShopWithEveryCodeArtifact(), systemFolder.Places, AllFiles(), Array.Empty<ItemRef>());

    // When
    store.DeleteCodeArtifacts(systemFolder.Path);

    // Then
    Assert.False(Directory.Exists(systemFolder.PathOf("code")));
    Assert.False(Directory.Exists(systemFolder.PathOf("flows")));
    Assert.False(Directory.Exists(systemFolder.PathOf("external-packages")));
    Assert.False(Directory.Exists(systemFolder.PathOf("package-groups")));
    Assert.True(File.Exists(systemFolder.PathOf(SystemFileName)));
    Assert.True(File.Exists(systemFolder.PathOf(Path.Combine("build-units", "orders.api.json"))));
  }

  private static async Task SaveApart(JsonSystemFolderStore store, TempFolder systemFolder, TempFolder artifactsFolder)
  {
    SystemPlaces places = SystemPlaces.Apart(systemFolder.Path, artifactsFolder.Path);
    SoftwareSystem system = ShopWithEveryCodeArtifact();
    system.SetLastRefreshedAt(RefreshedAt);
    List<ItemRef> files = AllFiles();
    files.Add(ItemRef.TheLastRefresh);
    await store.Save(system, places, files, Array.Empty<ItemRef>());
  }

  private static SoftwareSystem ShopWithEveryCodeArtifact()
  {
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, ApiId, "Orders API", null, null);

    FlowStep exit = new FlowStep("0", FlowNodeKind.Exit, null, "return", null, 5);
    MethodFlow placeFlow = new MethodFlow(new[] { exit });
    CodeNode service = new CodeNode(ServiceKey, CodeNodeKind.Type, "«class»", "Service", null, null);
    CodeNode place = new CodeNode(PlaceKey, CodeNodeKind.Member, "«method»", "Place", ServiceKey, ServiceKey, flow: placeFlow);
    BuildUnitCode code = new BuildUnitCode(GeneratedAt, null, new[] { service, place }, Array.Empty<Integration>(), true);
    system.SetBuildUnitCode(OrdersId, ApiId, code);

    system.SetExternalPackages(new[] { Serilog });
    MapLevelKey home = MapLevelKey.ForBox(Api, CodeKey.Parse("N:Orders"));
    system.AddPackageGroup(LoggingId, "Logging", null, new[] { "Serilog" }, home);
    return system;
  }

  private static List<ItemRef> AllFiles()
  {
    return new List<ItemRef>
    {
      ItemRef.TheSystem,
      ItemRef.ForComponent(OrdersId),
      ItemRef.ForBuildUnit(OrdersId, ApiId),
      ItemRef.ForBuildUnitCode(OrdersId, ApiId),
      ItemRef.ForExternalPackage(Serilog.Key),
      ItemRef.ForPackageGroup(LoggingId),
    };
  }
}
