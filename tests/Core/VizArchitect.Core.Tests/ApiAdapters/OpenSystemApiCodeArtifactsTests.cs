using VizArchitect.CodePort;
using VizArchitect.Core.Api;
using VizArchitect.Core.ApiAdapters;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.ApiAdapters;

public class OpenSystemApiCodeArtifactsTests
{
  private static readonly string FolderPath = Path.GetFullPath("/systems/shop");
  private static readonly string SystemFile = Path.Combine(FolderPath, "shop.vas");
  private static readonly string DefaultFolder = Path.Combine(CorePorts.ArtifactsRoot, "shop");
  private static readonly string PickedFolder = Path.GetFullPath("/elsewhere/shop-code");
  private static readonly ItemId Orders = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");

  [Fact]
  public async Task Current_GivesTheChoiceThisMachinesFolderAndWhetherAnyCodeIsThere()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddComponent(Orders, "Orders", null);
    system.AddBuildUnit(Orders, ApiId, "API", null, null);
    OpenSystemApi api = await OpenApi(new FakeSystemFolderStore(), system);

    // When
    SystemDto current = api.Current;

    // Then
    Assert.Equal(CodeArtifactsStorage.Machine, current.CodeArtifacts);
    Assert.Equal(DefaultFolder, current.CodeArtifactsFolder);
    Assert.True(current.HasNoCodeArtifacts);
  }

  [Fact]
  public async Task SetCodeArtifactsPlace_WithAPlanOpen_ChangesTheSystemNotThePlan()
  {
    // Given
    OpenSystem openSystem = await OpenShop(new FakeSystemFolderStore(), new SoftwareSystem(ItemId.Parse("shop"), "Shop", null));
    OpenSystemApi api = ApiOver(openSystem);
    api.StartPlan(ItemId.Parse("add-payments"), "Add payments", null, Array.Empty<string>());

    // When
    api.SetCodeArtifactsPlace(CodeArtifactsStorage.SystemFiles, null);

    // Then
    SystemDto current = api.Current;
    Assert.Equal(CodeArtifactsStorage.SystemFiles, current.CodeArtifacts);
    Assert.Null(current.CodeArtifactsFolder);
    Assert.Equal(CodeArtifactsStorage.SystemFiles, openSystem.System.CodeArtifactsStorage);
    Assert.Empty(Assert.Single(openSystem.System.Plans).Entries);
  }

  [Fact]
  public async Task CodeArtifactsFolderHolds_GivesWhatTheFolderHolds()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    store.HeldByFolder[PickedFolder] = new CodeArtifactsHeld(true, ItemId.Parse("bank"));
    OpenSystemApi api = await OpenApi(store, new SoftwareSystem(ItemId.Parse("shop"), "Shop", null));

    // When
    CodeArtifactsFolderCheckDto check = await api.CodeArtifactsFolderHolds(PickedFolder);

    // Then
    Assert.Equal(new CodeArtifactsFolderCheckDto(true, ItemId.Parse("bank")), check);
  }

  [Fact]
  public async Task PendingCodeArtifactsMove_GivesTheMoveTheNextSaveMakes()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    store.HeldByFolder[DefaultFolder] = new CodeArtifactsHeld(true, ItemId.Parse("shop"));
    OpenSystemApi api = await OpenApi(store, new SoftwareSystem(ItemId.Parse("shop"), "Shop", null));
    CodeArtifactsMoveDto? before = await api.PendingCodeArtifactsMove();
    api.SetCodeArtifactsPlace(CodeArtifactsStorage.Machine, PickedFolder);

    // When
    CodeArtifactsMoveDto? move = await api.PendingCodeArtifactsMove();

    // Then
    Assert.Null(before);
    Assert.Equal(new CodeArtifactsMoveDto(DefaultFolder, PickedFolder, true), move);
  }

  [Fact]
  public async Task Save_PassesTheCarryOver()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    store.HeldByFolder[DefaultFolder] = new CodeArtifactsHeld(true, ItemId.Parse("shop"));
    OpenSystemApi api = await OpenApi(store, new SoftwareSystem(ItemId.Parse("shop"), "Shop", null));
    api.SetCodeArtifactsPlace(CodeArtifactsStorage.Machine, PickedFolder);

    // When
    await api.Save(null, CodeArtifactsCarryOver.Delete);

    // Then
    Assert.Equal(new[] { DefaultFolder }, store.Deletes);
  }

  [Fact]
  public async Task DeleteMachineCodeArtifacts_DeletesTheOpenSystemsOwn()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    OpenSystemApi api = await OpenApi(store, new SoftwareSystem(ItemId.Parse("shop"), "Shop", null));

    // When
    await api.DeleteMachineCodeArtifacts();

    // Then
    Assert.Equal(new[] { DefaultFolder }, store.Deletes);
  }

  [Fact]
  public async Task Current_ThisSystemsFiles_StillProposesAMachineFolder()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.SetCodeArtifactsStorage(CodeArtifactsStorage.SystemFiles);
    OpenSystemApi api = await OpenApi(new FakeSystemFolderStore(), system);

    // When
    SystemDto current = api.Current;

    // Then
    Assert.Null(current.CodeArtifactsFolder);
    Assert.Equal(DefaultFolder, current.ProposedCodeArtifactsFolder);
  }

  private static async Task<OpenSystemApi> OpenApi(FakeSystemFolderStore store, SoftwareSystem system)
  {
    OpenSystem openSystem = await OpenShop(store, system);
    return ApiOver(openSystem);
  }

  private static async Task<OpenSystem> OpenShop(FakeSystemFolderStore store, SoftwareSystem system)
  {
    store.PutSystem(FolderPath, system);
    OpenSystemPorts ports = CorePorts.With(store, new FakeCodeLocationSettings());
    return await new SystemSessions(ports, FrontEnd.Desktop).Open(SystemFile);
  }

  private static OpenSystemApi ApiOver(OpenSystem openSystem)
  {
    IReadOnlyList<ICodeAdapter> adapters = new ICodeAdapter[] { new FakeCodeAdapter() };
    return new OpenSystemApi(openSystem, adapters, new FakeDiskProbe());
  }
}
