using VizArchitect.CodePort;
using VizArchitect.Core.Api;
using VizArchitect.Core.ApiAdapters;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Settings;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.ApiAdapters;

public class OpenSystemApiTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly IReadOnlyList<ICodeAdapter> Adapters = new ICodeAdapter[] { new FakeCodeAdapter() };
  private static readonly CodeKey OrderTypeKey = CodeKey.Parse("T:Shop.Order");

  [Fact]
  public void Current_IsTheSystemAsItIsNow()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(null, null);
    OpenSystemApi api = new OpenSystemApi(openSystem, Adapters, new FakeDiskProbe());

    // When
    openSystem.Apply(new AddComponentChange(OrdersId, "Orders", null));

    // Then
    ComponentDto component = Assert.Single(api.Current.Components);
    Assert.Equal(OrdersId, component.Id);
    Assert.Equal("Shop", api.Current.Name);
  }

  [Fact]
  public void FolderPathHasUnsavedChangesAndCodeLocation_ComeFromTheOpenSystem()
  {
    // Given
    string folderPath = Path.GetFullPath("/systems/shop");
    string codeLocation = Path.GetFullPath("/code/shop");
    MachineCodeLocation machine = new MachineCodeLocation(codeLocation, null);
    OpenSystem openSystem = NewOpenSystem(folderPath, machine);

    // When
    OpenSystemApi api = new OpenSystemApi(openSystem, Adapters, new FakeDiskProbe());

    // Then
    Assert.Equal(folderPath, api.FolderPath);
    Assert.False(api.HasUnsavedChanges);
    Assert.Equal(codeLocation, api.CodeLocation);
  }

  [Fact]
  public async Task Changed_IsRaisedWhenTheOpenSystemChanges_WithItsIdChange()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(Path.GetFullPath("/systems/shop"), null);
    openSystem.Apply(new AddComponentChange(OrdersId, "Orders", null));
    OpenSystemApi api = new OpenSystemApi(openSystem, Adapters, new FakeDiskProbe());
    List<ItemIdChange?> idChanges = new List<ItemIdChange?>();
    api.Changed += (sender, args) => idChanges.Add(args.IdChange);
    ItemId newId = ItemId.Parse("orders-service");

    // When
    openSystem.Apply(new EditComponentChange(OrdersId, newId, "Orders service", null));
    await openSystem.Save(null);

    // Then
    ItemIdChange expected = new ItemIdChange(ItemKind.Component, null, OrdersId, newId);
    Assert.Equal(new ItemIdChange?[] { expected, null }, idChanges);
  }

  [Fact]
  public void CodeLocations_SayWhySharingIsNotPossibleBeforeTheFirstSave()
  {
    // Given
    string machinePath = Path.GetFullPath("/code/shop");
    MachineCodeLocation machine = new MachineCodeLocation(machinePath, CodeLocationSource.Machine);
    OpenSystem neverSaved = NewOpenSystem(null, machine);
    OpenSystem saved = NewOpenSystem(Path.GetFullPath("/systems/shop"), machine);
    saved.System.SetSharedCodeLocation("../code");

    // When
    CodeLocationsDto neverSavedLocations = new OpenSystemApi(neverSaved, Adapters, new FakeDiskProbe()).CodeLocations;
    CodeLocationsDto savedLocations = new OpenSystemApi(saved, Adapters, new FakeDiskProbe()).CodeLocations;

    // Then
    Assert.Equal(OpenSystem.SaveBeforeSharingReason, neverSavedLocations.CannotShareReason);
    Assert.Null(savedLocations.CannotShareReason);
    Assert.Equal(machinePath, savedLocations.MachinePath);
    Assert.Equal("../code", savedLocations.SharedPath);
    Assert.Equal(CodeLocationSource.Machine, savedLocations.PickedSource);
  }

  [Fact]
  public async Task Save_SavesTheOpenSystemAndRaisesChanged()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    SystemSessions sessions = new SystemSessions(CorePorts.With(store, new FakeCodeLocationSettings()), FrontEnd.Desktop);
    OpenSystemApi api = new OpenSystemApi(sessions.CreateNew("shop", "Shop", null), Adapters, new FakeDiskProbe());
    List<ItemIdChange?> idChanges = new List<ItemIdChange?>();
    api.Changed += (sender, args) => idChanges.Add(args.IdChange);
    string folderPath = Path.GetFullPath("/systems/shop");

    // When
    await api.Save(folderPath);

    // Then
    FakeSystemFolderStore.SaveCall call = Assert.Single(store.SaveCalls);
    Assert.Equal(folderPath, call.FolderPath);
    Assert.False(api.HasUnsavedChanges);
    Assert.Equal(folderPath, api.FolderPath);
    Assert.Equal(new ItemIdChange?[] { null }, idChanges);
  }

  [Fact]
  public void Changed_CarriesTheChangesSummary()
  {
    // Given
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(null, null), Adapters, new FakeDiskProbe());
    List<ChangeSummaryDto?> summaries = new List<ChangeSummaryDto?>();
    api.Changed += (sender, args) => summaries.Add(args.Summary);

    // When
    api.AddComponent(ItemId.Parse("orders"), "Orders", null);

    // Then
    ChangeSummaryDto summary = Assert.Single(summaries)!;
    Assert.Equal(ChangeAction.Added, summary.Action);
    Assert.Equal(ItemKind.Component, summary.ItemKind);
    Assert.Equal(new[] { "Orders" }, summary.ItemNames);
    Assert.Null(summary.PlanId);
  }

  [Fact]
  public async Task Save_RaisesASavedSummary()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    SystemSessions sessions = new SystemSessions(CorePorts.With(store, new FakeCodeLocationSettings()), FrontEnd.Desktop);
    OpenSystemApi api = new OpenSystemApi(sessions.CreateNew("shop", "Shop", null), Adapters, new FakeDiskProbe());
    List<ChangeSummaryDto?> summaries = new List<ChangeSummaryDto?>();
    api.Changed += (sender, args) => summaries.Add(args.Summary);

    // When
    await api.Save(Path.GetFullPath("/systems/shop"));

    // Then
    ChangeSummaryDto summary = Assert.Single(summaries)!;
    Assert.Equal(ChangeAction.Saved, summary.Action);
    Assert.Equal(new[] { "Shop" }, summary.ItemNames);
  }

  [Fact]
  public async Task Save_WhenTheStoreFails_LetsTheErrorThrough()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    store.SaveFailure = new IOException("The disk is full.");
    SystemSessions sessions = new SystemSessions(CorePorts.With(store, new FakeCodeLocationSettings()), FrontEnd.Desktop);
    OpenSystemApi api = new OpenSystemApi(sessions.CreateNew("shop", "Shop", null), Adapters, new FakeDiskProbe());

    // When / Then
    await Assert.ThrowsAsync<IOException>(() => api.Save(Path.GetFullPath("/systems/shop")));
    Assert.True(api.HasUnsavedChanges);
  }

  [Fact]
  public void EditSystemDetails_ChangesTheSystemAsUnsavedWork()
  {
    // Given
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(Path.GetFullPath("/systems/shop"), null), Adapters, new FakeDiskProbe());
    ItemId newId = ItemId.Parse("store");

    // When
    api.EditSystemDetails(newId, "Store", "Online store");

    // Then
    Assert.Equal(newId, api.Current.Id);
    Assert.Equal("Store", api.Current.Name);
    Assert.Equal("Online store", api.Current.Description);
    Assert.True(api.HasUnsavedChanges);
  }

  [Fact]
  public void EditSystemDetails_WithABlankName_ThrowsAndChangesNothing()
  {
    // Given
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(Path.GetFullPath("/systems/shop"), null), Adapters, new FakeDiskProbe());

    // When / Then
    Assert.Throws<DomainRuleException>(() => api.EditSystemDetails(ItemId.Parse("store"), " ", null));
    Assert.Equal("Shop", api.Current.Name);
    Assert.False(api.HasUnsavedChanges);
  }

  [Fact]
  public async Task SetMachineCodeLocation_IsUsedAndRaisesChanged()
  {
    // Given
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(Path.GetFullPath("/systems/shop"), null), Adapters, new FakeDiskProbe());
    int timesChanged = 0;
    api.Changed += (sender, args) => timesChanged++;
    string codePath = Path.GetFullPath("/code/shop");

    // When
    await api.SetMachineCodeLocation(codePath);

    // Then
    Assert.Equal(codePath, api.CodeLocation);
    Assert.Equal(codePath, api.CodeLocations.MachinePath);
    Assert.False(api.HasUnsavedChanges);
    Assert.Equal(1, timesChanged);
  }

  [Fact]
  public async Task SetSharedCodeLocation_OnANeverSavedSystem_ThrowsTheSaveFirstReason()
  {
    // Given
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(null, null), Adapters, new FakeDiskProbe());

    // When
    DomainRuleException error = await Assert.ThrowsAsync<DomainRuleException>(
      () => api.SetSharedCodeLocation(Path.GetFullPath("/code/shop")));

    // Then
    Assert.Equal(OpenSystem.SaveBeforeSharingReason, error.Message);
  }

  [Fact]
  public async Task PickCodeLocationSource_SwitchesWhichIsUsed()
  {
    // Given
    string folderPath = Path.GetFullPath("/systems/shop");
    string machinePath = Path.GetFullPath("/code/mine");
    OpenSystem openSystem = NewOpenSystem(folderPath, new MachineCodeLocation(machinePath, CodeLocationSource.Machine));
    openSystem.System.SetSharedCodeLocation("../shared-code");
    OpenSystemApi api = new OpenSystemApi(openSystem, Adapters, new FakeDiskProbe());

    // When
    await api.PickCodeLocationSource(CodeLocationSource.Shared);

    // Then
    Assert.Equal(CodeLocationSource.Shared, api.CodeLocations.PickedSource);
    Assert.NotEqual(machinePath, api.CodeLocation);
  }

  [Fact]
  public void CodePathFor_TurnsAFullPathInsideTheCodeLocationIntoARelativeOne()
  {
    // Given
    string codeLocation = Path.GetFullPath("/code/shop");
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(null, new MachineCodeLocation(codeLocation, null)), Adapters, new FakeDiskProbe());
    string fullPath = Path.Combine(codeLocation, "src", "Orders.Api");

    // When
    CodePath codePath = api.CodePathFor(fullPath);

    // Then
    Assert.Equal("src/Orders.Api", codePath.Value);
  }

  [Fact]
  public void AddExternalSystem_ShowsItInCurrent()
  {
    // Given
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(Path.GetFullPath("/systems/shop"), null), Adapters, new FakeDiskProbe());
    ItemId paymentsId = ItemId.Parse("payments");

    // When
    api.AddExternalSystem(paymentsId, "Payments", "Takes card payments");

    // Then
    ExternalSystemDto externalSystem = Assert.Single(api.Current.ExternalSystems);
    Assert.Equal(new ExternalSystemDto(paymentsId, "Payments", "Takes card payments"), externalSystem);
    Assert.True(api.HasUnsavedChanges);
  }

  [Fact]
  public void EditExternalSystem_ShowsTheChangeInCurrent()
  {
    // Given
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(Path.GetFullPath("/systems/shop"), null), Adapters, new FakeDiskProbe());
    ItemId paymentsId = ItemId.Parse("payments");
    ItemId cardsId = ItemId.Parse("cards");
    api.AddExternalSystem(paymentsId, "Payments", null);
    ItemIdChange? idChange = null;
    api.Changed += (sender, args) => idChange = args.IdChange;

    // When
    api.EditExternalSystem(paymentsId, cardsId, "Cards", "Takes cards");

    // Then
    Assert.Equal(new ExternalSystemDto(cardsId, "Cards", "Takes cards"), Assert.Single(api.Current.ExternalSystems));
    Assert.Equal(new ItemIdChange(ItemKind.ExternalSystem, null, paymentsId, cardsId), idChange);
  }

  [Fact]
  public void RemoveExternalSystem_TakesItOutOfCurrent()
  {
    // Given
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(Path.GetFullPath("/systems/shop"), null), Adapters, new FakeDiskProbe());
    ItemId paymentsId = ItemId.Parse("payments");
    api.AddExternalSystem(paymentsId, "Payments", null);

    // When
    api.RemoveExternalSystem(paymentsId);

    // Then
    Assert.Empty(api.Current.ExternalSystems);
  }

  [Fact]
  public void AddComponent_AddsItAsUnsavedWork()
  {
    // Given
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(Path.GetFullPath("/systems/shop"), null), Adapters, new FakeDiskProbe());

    // When
    api.AddComponent(OrdersId, "Orders", "Takes orders");

    // Then
    ComponentDto component = Assert.Single(api.Current.Components);
    Assert.Equal("Orders", component.Name);
    Assert.Equal("Takes orders", component.Description);
    Assert.True(api.HasUnsavedChanges);
  }

  [Fact]
  public void AddComponent_WithATakenName_Throws()
  {
    // Given
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(null, null), Adapters, new FakeDiskProbe());
    api.AddComponent(OrdersId, "Orders", null);

    // When / Then
    Assert.Throws<DomainRuleException>(() => api.AddComponent(ItemId.Parse("orders-2"), "orders", null));
    Assert.Single(api.Current.Components);
  }

  [Fact]
  public void EditComponent_WithANewId_RaisesChangedWithTheIdChange()
  {
    // Given
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(null, null), Adapters, new FakeDiskProbe());
    api.AddComponent(OrdersId, "Orders", null);
    List<ItemIdChange?> idChanges = new List<ItemIdChange?>();
    api.Changed += (sender, args) => idChanges.Add(args.IdChange);
    ItemId newId = ItemId.Parse("orders-service");

    // When
    api.EditComponent(OrdersId, newId, "Orders service", null);

    // Then
    Assert.Equal(newId, Assert.Single(api.Current.Components).Id);
    Assert.Equal(new ItemIdChange?[] { new ItemIdChange(ItemKind.Component, null, OrdersId, newId) }, idChanges);
  }

  [Fact]
  public void RemoveComponent_RemovesItAndItsBuildUnits()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(null, null);
    openSystem.Apply(new AddComponentChange(OrdersId, "Orders", null));
    openSystem.Apply(new AddBuildUnitChange(OrdersId, ItemId.Parse("api"), "API", null, null));
    openSystem.Apply(new AddComponentChange(ItemId.Parse("billing"), "Billing", null));
    OpenSystemApi api = new OpenSystemApi(openSystem, Adapters, new FakeDiskProbe());

    // When
    api.RemoveComponent(OrdersId);

    // Then
    Assert.Equal("billing", Assert.Single(api.Current.Components).Id.Value);
  }

  [Fact]
  public void RemoveItems_RaisesChangedOnceThenThrowsNamingRefusedItems()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(null, null);
    openSystem.Apply(new AddComponentChange(OrdersId, "Orders", null));
    openSystem.Apply(new AddComponentChange(ItemId.Parse("billing"), "Billing", null));
    openSystem.System.SetExternalPackages(new[] { new ExternalPackage("Serilog", "3.1.0", false, Array.Empty<CodeNode>()) });
    OpenSystemApi api = new OpenSystemApi(openSystem, Adapters, new FakeDiskProbe());
    List<ChangeSummaryDto?> summaries = new List<ChangeSummaryDto?>();
    api.Changed += (sender, args) => summaries.Add(args.Summary);
    PlanItemRef[] items =
    {
      PlanItemRef.ForComponent(OrdersId),
      PlanItemRef.ForComponent(ItemId.Parse("billing")),
      PlanItemRef.ForBox(ItemKind.ExternalPackage, CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage(openSystem.System.ExternalPackages[0].Key))),
    };

    // When
    DomainRuleException exception = Assert.Throws<DomainRuleException>(() => api.RemoveItems(items));

    // Then
    Assert.Empty(api.Current.Components);
    Assert.Contains("Serilog", exception.Message);
    ChangeSummaryDto summary = Assert.Single(summaries)!;
    Assert.Equal(ChangeAction.Removed, summary.Action);
    Assert.Equal(2, summary.Count);
    Assert.Equal(1, summary.RefusedCount);
  }

  [Fact]
  public void AddBuildUnit_AddsItToItsComponent()
  {
    // Given
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(null, null), Adapters, new FakeDiskProbe());
    api.AddComponent(OrdersId, "Orders", null);
    CodePath codePath = CodePath.Parse("src/Orders.Api");

    // When
    api.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", "Web API", codePath, null);

    // Then
    BuildUnitDto buildUnit = Assert.Single(api.Current.Components[0].BuildUnits);
    Assert.Equal("Orders API", buildUnit.Name);
    Assert.Equal("Web API", buildUnit.Description);
    Assert.Equal(codePath, buildUnit.CodePath);
    Assert.Equal(OrdersId, buildUnit.ComponentId);
  }

  [Fact]
  public void AddBuildUnit_WithATakenIdInTheComponent_Throws()
  {
    // Given
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(null, null), Adapters, new FakeDiskProbe());
    ItemId apiId = ItemId.Parse("api");
    api.AddComponent(OrdersId, "Orders", null);
    api.AddBuildUnit(OrdersId, apiId, "Orders API", null, null, null);

    // When / Then
    Assert.Throws<DomainRuleException>(() => api.AddBuildUnit(OrdersId, apiId, "Another API", null, null, null));
    Assert.Single(api.Current.Components[0].BuildUnits);
  }

  [Fact]
  public void EditBuildUnit_WithANewId_RaisesChangedNamingItsComponent()
  {
    // Given
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(null, null), Adapters, new FakeDiskProbe());
    ItemId oldId = ItemId.Parse("api");
    ItemId newId = ItemId.Parse("web-api");
    api.AddComponent(OrdersId, "Orders", null);
    api.AddBuildUnit(OrdersId, oldId, "API", null, null, null);
    List<ItemIdChange?> idChanges = new List<ItemIdChange?>();
    api.Changed += (sender, args) => idChanges.Add(args.IdChange);

    // When
    api.EditBuildUnit(OrdersId, oldId, newId, "Web API", null, null, null);

    // Then
    Assert.Equal(newId, Assert.Single(api.Current.Components[0].BuildUnits).Id);
    Assert.Equal(new ItemIdChange?[] { new ItemIdChange(ItemKind.BuildUnit, OrdersId, oldId, newId) }, idChanges);
  }

  [Fact]
  public void RemoveBuildUnit_RemovesIt()
  {
    // Given
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(null, null), Adapters, new FakeDiskProbe());
    ItemId apiId = ItemId.Parse("api");
    api.AddComponent(OrdersId, "Orders", null);
    api.AddBuildUnit(OrdersId, apiId, "API", null, null, null);

    // When
    api.RemoveBuildUnit(OrdersId, apiId);

    // Then
    Assert.Empty(api.Current.Components[0].BuildUnits);
  }

  [Fact]
  public void SourcePointsOn_BuildUnit_ReturnsTheBuiltInSourcePointsAsDtos()
  {
    // Given
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(null, null), Adapters, new FakeDiskProbe());

    // When
    IReadOnlyList<SourcePointDto> points = api.SourcePointsOn(ItemKind.BuildUnit);

    // Then
    Assert.Equal(
      new[]
      {
        new SourcePointDto(ItemId.Parse("package-manager"), "package manager", IntegrationIcon.Package),
        new SourcePointDto(ItemId.Parse("source-reference"), "source reference", IntegrationIcon.Package),
      },
      points);
  }

  [Fact]
  public void LinkTargetsFor_ReturnsPairsAndATargetPerBuildUnit()
  {
    // Given
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(null, null), Adapters, new FakeDiskProbe());
    ItemId webId = ItemId.Parse("web");
    ItemId domainId = ItemId.Parse("domain");
    ItemId packageManagerId = ItemId.Parse("package-manager");
    api.AddComponent(OrdersId, "Orders", null);
    api.AddBuildUnit(OrdersId, webId, "Web", null, null, null);
    api.AddBuildUnit(OrdersId, domainId, "Domain", null, null, null);

    // When
    LinkEndRef web = LinkEndRef.ForBuildUnit(OrdersId, webId);
    LinkTargetsDto targets = api.LinkTargetsFor(web, packageManagerId);

    // Then
    LinkPairDto pair = new LinkPairDto(
      ItemId.Parse("package-reference"),
      "package reference",
      ItemId.Parse("package"),
      "package",
      IntegrationIcon.Package);
    Assert.Equal(new[] { pair }, targets.Pairs);
    KeyValuePair<ItemId, LinkTargetDto> target = Assert.Single(targets.Targets);
    Assert.Equal(domainId, target.Key);
    Assert.Equal(new LinkTargetDto(pair, null), target.Value);
  }

  [Fact]
  public void AddIntegration_BetweenSystems_ShowsInCurrentWithSystemEnds()
  {
    // Given
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(Path.GetFullPath("/systems/shop"), null), Adapters, new FakeDiskProbe());
    ItemId paymentsId = ItemId.Parse("payments");
    api.AddExternalSystem(paymentsId, "Payments", null);
    LinkEndRef shop = LinkEndRef.ForSystem(api.Current.Id);
    LinkEndRef payments = LinkEndRef.ForExternalSystem(paymentsId);

    IntegrationRef link = new IntegrationRef(
      shop,
      ItemId.Parse("system-dependency"),
      payments,
      ItemId.Parse("system-dependency-target"),
      ItemId.Parse("calls-out-to"));

    // When
    api.AddIntegration(link);

    // Then
    IntegrationDto integration = Assert.Single(api.Current.Integrations);
    Assert.Equal(link, integration.Link);
    Assert.Equal("calls out to", integration.PatternName);
  }

  [Fact]
  public void LinkTargetsFor_FromASystem_KeysTargetsBySystemId()
  {
    // Given
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(Path.GetFullPath("/systems/shop"), null), Adapters, new FakeDiskProbe());
    ItemId paymentsId = ItemId.Parse("payments");
    api.AddExternalSystem(paymentsId, "Payments", null);
    LinkEndRef payments = LinkEndRef.ForExternalSystem(paymentsId);

    // When
    LinkTargetsDto targets = api.LinkTargetsFor(payments, ItemId.Parse("system-dependency"));

    // Then
    KeyValuePair<ItemId, LinkTargetDto> target = Assert.Single(targets.Targets);
    Assert.Equal(api.Current.Id, target.Key);
    Assert.Equal(ItemId.Parse("calls-out-to"), target.Value.Pair!.Value.PatternId);
  }

  [Fact]
  public void AddIntegration_AppliesAPendingChangeAndRaisesChanged()
  {
    // Given
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(Path.GetFullPath("/systems/shop"), null), Adapters, new FakeDiskProbe());
    api.AddComponent(OrdersId, "Orders", null);
    api.AddBuildUnit(OrdersId, ItemId.Parse("web"), "Web", null, null, null);
    api.AddBuildUnit(OrdersId, ItemId.Parse("domain"), "Domain", null, null, null);
    int changedCount = 0;
    api.Changed += (sender, args) => changedCount++;
    LinkEndRef source = LinkEndRef.ForBuildUnit(OrdersId, ItemId.Parse("web"));
    LinkEndRef target = LinkEndRef.ForBuildUnit(OrdersId, ItemId.Parse("domain"));
    IntegrationRef link = new IntegrationRef(
      source,
      ItemId.Parse("package-manager"),
      target,
      ItemId.Parse("package"),
      ItemId.Parse("package-reference"));

    // When
    api.AddIntegration(link);

    // Then
    Assert.Equal(link, Assert.Single(api.Current.Integrations).Link);
    Assert.True(api.HasUnsavedChanges);
    Assert.Equal(1, changedCount);
  }

  [Fact]
  public void RemoveIntegration_AppliesAPendingChange()
  {
    // Given
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(Path.GetFullPath("/systems/shop"), null), Adapters, new FakeDiskProbe());
    api.AddComponent(OrdersId, "Orders", null);
    api.AddBuildUnit(OrdersId, ItemId.Parse("web"), "Web", null, null, null);
    api.AddBuildUnit(OrdersId, ItemId.Parse("domain"), "Domain", null, null, null);
    LinkEndRef source = LinkEndRef.ForBuildUnit(OrdersId, ItemId.Parse("web"));
    LinkEndRef target = LinkEndRef.ForBuildUnit(OrdersId, ItemId.Parse("domain"));
    IntegrationRef link = new IntegrationRef(
      source,
      ItemId.Parse("package-manager"),
      target,
      ItemId.Parse("package"),
      ItemId.Parse("package-reference"));
    api.AddIntegration(link);

    // When
    api.RemoveIntegration(link);

    // Then
    Assert.Empty(api.Current.Integrations);
    Assert.True(api.HasUnsavedChanges);
  }

  [Fact]
  public void EditLockAndCanEdit_ShowAnotherHoldersLock()
  {
    // Given
    FakeEditLockStore lockStore = new FakeEditLockStore();
    FakeClock clock = FakeClock.AtTen();
    string folderPath = "/systems/shop";
    DateTimeOffset since = clock.Now.AddMinutes(-5);
    lockStore.Put(folderPath, new EditLockRecord(EditLockRecord.SessionHolder, "session-1", "build-box", since, clock.Now));
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    OpenSystemPorts ports = CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings(), lockStore, clock);
    OpenSystemApi api = new OpenSystemApi(new OpenSystem(system, folderPath, ports, Editor.Desktop()), Array.Empty<ICodeAdapter>(), new FakeDiskProbe());

    // When
    EditLockDto? editLock = api.EditLock;
    bool canEdit = api.CanEdit;

    // Then
    Assert.Equal(new EditLockDto(EditLockHolder.CliSession, since, "build-box", false, true), editLock);
    Assert.False(canEdit);
  }

  [Fact]
  public void CodeMapFor_WithOpenDiffsAndNoPlanOpen_ThrowsDomainRuleException()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(null, null);
    OpenSystemApi api = new OpenSystemApi(openSystem, Adapters, new FakeDiskProbe());
    DiffOpeningRequest openDiffs = new DiffOpeningRequest(Array.Empty<CodeBoxRef>());
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForSystem(), Array.Empty<CodeBoxRef>(), false, OpenDiffs: openDiffs);

    // When
    Action read = () => api.CodeMapFor(request);

    // Then
    Assert.Throws<DomainRuleException>(read);
  }

  private static OpenSystem NewOpenSystem(string? folderPath, MachineCodeLocation? machine)
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    return new OpenSystem(system, folderPath, CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings()), Editor.Desktop(), machine);
  }

  [Fact]
  public void LanguageAdapters_ListsEveryRegisteredAdapter()
  {
    // Given
    FakeCodeAdapter csharp = new FakeCodeAdapter();
    FakeCodeAdapter typeScript = new FakeCodeAdapter();
    typeScript.Id = ItemId.Parse("typescript");
    typeScript.Name = "TypeScript";
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(null, null), new ICodeAdapter[] { csharp, typeScript }, new FakeDiskProbe());

    // When
    IReadOnlyList<LanguageAdapterDto> adapters = api.LanguageAdapters;

    // Then
    Assert.Equal(
      new[]
      {
        new LanguageAdapterDto(ItemId.Parse("csharp"), "C#"),
        new LanguageAdapterDto(ItemId.Parse("typescript"), "TypeScript"),
      },
      adapters);
  }

  [Fact]
  public void AddBuildUnit_UnknownLanguageAdapter_Throws()
  {
    // Given
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(null, null), Adapters, new FakeDiskProbe());
    api.AddComponent(OrdersId, "Orders", null);
    ItemId unknown = ItemId.Parse("cobol");

    // When
    DomainRuleException exception = Assert.Throws<DomainRuleException>(
      () => api.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, unknown));

    // Then
    Assert.Equal("There's no language adapter with the ID \"cobol\".", exception.Message);
    Assert.Empty(api.Current.Components[0].BuildUnits);
  }

  [Fact]
  public void EditBuildUnit_UnknownLanguageAdapter_Throws()
  {
    // Given
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(null, null), Adapters, new FakeDiskProbe());
    ItemId apiId = ItemId.Parse("api");
    api.AddComponent(OrdersId, "Orders", null);
    api.AddBuildUnit(OrdersId, apiId, "Orders API", null, null, null);

    // When / Then
    Assert.Throws<DomainRuleException>(
      () => api.EditBuildUnit(OrdersId, apiId, apiId, "Orders API", null, null, ItemId.Parse("cobol")));
  }

  [Fact]
  public void AddBuildUnit_KnownLanguageAdapter_KeepsIt()
  {
    // Given
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(null, null), Adapters, new FakeDiskProbe());
    api.AddComponent(OrdersId, "Orders", null);
    ItemId csharp = ItemId.Parse("csharp");

    // When
    api.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, csharp);

    // Then
    Assert.Equal(csharp, Assert.Single(api.Current.Components[0].BuildUnits).LanguageAdapterId);
  }

  [Fact]
  public async Task GenerateCode_RunsAndRaisesChangedOnce()
  {
    // Given
    string codeLocation = Path.GetFullPath("/code/shop");
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    CodeNodeInfo service = new CodeNodeInfo(CodeKey.Parse("T:Orders.Service"), CodeNodeKind.Type, "«class»", "Service", null, null);
    adapter.Script(Path.Combine(codeLocation, "Api.csproj"), new CodeReadResult(new[] { service }, Array.Empty<CodeLinkInfo>(), Array.Empty<string>(), Array.Empty<CodePackageInfo>(), null));
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(null, new MachineCodeLocation(codeLocation, null)), new ICodeAdapter[] { adapter }, new FakeDiskProbe());
    ItemId apiId = ItemId.Parse("api");
    api.AddComponent(OrdersId, "Orders", null);
    api.AddBuildUnit(OrdersId, apiId, "Orders API", null, CodePath.Parse("Api.csproj"), adapter.Id);
    int changedCount = 0;
    api.Changed += (sender, args) => changedCount++;

    // When
    await api.GenerateCode(new[] { new BuildUnitRef(OrdersId, apiId) }, new RecordingProgress<GenerationProgressDto>());

    // Then
    Assert.Equal(1, changedCount);
    BuildUnitDto buildUnit = api.Current.Components[0].BuildUnits[0];
    Assert.True(buildUnit.HasCode);
    Assert.NotNull(buildUnit.LastGeneratedAt);
    Assert.Null(buildUnit.CodeProblem);
  }

  [Fact]
  public async Task GenerateCode_UnknownBuildUnit_Throws()
  {
    // Given
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(null, null), Adapters, new FakeDiskProbe());
    api.AddComponent(OrdersId, "Orders", null);

    // When / Then
    await Assert.ThrowsAsync<DomainRuleException>(() => api.GenerateCode(new[] { new BuildUnitRef(OrdersId, ItemId.Parse("nope")) }, new RecordingProgress<GenerationProgressDto>()));
  }

  [Fact]
  public async Task IsGenerating_FollowsTheRun()
  {
    // Given
    string codeLocation = Path.GetFullPath("/code/shop");
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    adapter.Gate = new TaskCompletionSource();
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(null, new MachineCodeLocation(codeLocation, null)), new ICodeAdapter[] { adapter }, new FakeDiskProbe());
    ItemId apiId = ItemId.Parse("api");
    api.AddComponent(OrdersId, "Orders", null);
    api.AddBuildUnit(OrdersId, apiId, "Orders API", null, CodePath.Parse("Api.csproj"), adapter.Id);

    // When
    Task run = api.GenerateCode(new[] { new BuildUnitRef(OrdersId, apiId) }, new RecordingProgress<GenerationProgressDto>());
    bool isGeneratingDuring = api.IsGenerating;
    adapter.Gate.SetResult();
    await run;

    // Then
    Assert.True(isGeneratingDuring);
    Assert.False(api.IsGenerating);
  }

  [Fact]
  public void CodeMapFor_MapsBoxesAndPath()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(null, null);
    SoftwareSystem system = openSystem.System;
    ItemId apiId = ItemId.Parse("api");
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, apiId, "Orders API", null, null);
    CodeNode space = new CodeNode(CodeKey.Parse("N:Shop"), CodeNodeKind.Namespace, "«namespace»", "Shop", null, null);
    CodeNode type = new CodeNode(CodeKey.Parse("T:Shop.Order"), CodeNodeKind.Type, "«class»", "Order", space.Key, null);
    system.SetBuildUnitCode(OrdersId, apiId, new BuildUnitCode(DateTimeOffset.Now, null, new[] { space, type }, Array.Empty<Integration>()));
    OpenSystemApi api = new OpenSystemApi(openSystem, Adapters, new FakeDiskProbe());
    CodeOwnerRef owner = CodeOwnerRef.ForBuildUnit(OrdersId, apiId);
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForBox(CodeBoxRef.ForNode(owner, space.Key)), Array.Empty<CodeBoxRef>(), false);

    // When
    CodeMapDto map = api.CodeMapFor(request);

    // Then
    CodeBoxDto box = Assert.Single(map.Boxes);
    Assert.Equal(CodeBoxRef.ForNode(owner, type.Key), box.Ref);
    Assert.Equal("Order", box.Name);
    Assert.Equal("«class»", box.KindLabel);
    Assert.Equal(CodeNodeKind.Type, box.Kind);
    Assert.Equal(CodeOwnership.Viewed, box.Ownership);
    Assert.True(box.CanExpand);
    Assert.Equal(new[] { "Orders API", "Shop" }, map.Path.Select(crumb => crumb.Name));
    Assert.Equal(CodeScopeRef.ForBox(CodeBoxRef.ForOwner(owner)), map.Path[0].Scope);
  }

  [Fact]
  public void MethodFlowFor_Member_ReturnsTreeWithClassBoxLabels()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(null, null);
    SoftwareSystem system = openSystem.System;
    ItemId apiId = ItemId.Parse("api");
    CodeOwner apiOwner = CodeOwner.ForBuildUnit(OrdersId, apiId);
    CodeNode shop = new CodeNode(CodeKey.Parse("N:Shop"), CodeNodeKind.Namespace, "«namespace»", "Shop", null, null);
    CodeNode sales = new CodeNode(CodeKey.Parse("N:Shop.Sales"), CodeNodeKind.Namespace, "«namespace»", "Sales", shop.Key, null);
    CodeNode service = new CodeNode(CodeKey.Parse("T:Shop.Sales.Service"), CodeNodeKind.Type, "«class»", "Service", sales.Key, null);
    CodeNode store = new CodeNode(CodeKey.Parse("T:Shop.Sales.Store"), CodeNodeKind.Type, "«class»", "Store", sales.Key, null);
    CodeNode json = new CodeNode(CodeKey.Parse("N:Json"), CodeNodeKind.Namespace, "«namespace»", "Json", null, null);
    CodeNode convert = new CodeNode(CodeKey.Parse("T:Json.Convert"), CodeNodeKind.Type, "«class»", "Convert", json.Key, null);
    CodeNode write = new CodeNode(CodeKey.Parse("M:Json.Convert.Write"), CodeNodeKind.Member, "«method»", "Write()", convert.Key, convert.Key);
    ExternalPackage package = new ExternalPackage("Json", "1.0.0", false, new[] { json, convert, write });
    MethodFlow saveFlow = new MethodFlow(new[] { FlowStep.ForExit("0", "return", 3) });
    CodeNode save = new CodeNode(CodeKey.Parse("M:Shop.Sales.Store.Save"), CodeNodeKind.Member, "«method»", "Save()", store.Key, store.Key, flow: saveFlow);
    MethodFlow placeFlow = new MethodFlow(new[]
    {
      FlowStep.ForMemberUse("0", LinkEnd.ForCode(ItemKind.Member, apiOwner, save.Key), 10),
      FlowStep.ForMemberUse("1", LinkEnd.ForCode(ItemKind.Member, CodeOwner.ForPackage(package.Key), write.Key), 11),
    });
    CodeNode place = new CodeNode(CodeKey.Parse("M:Shop.Sales.Service.Place"), CodeNodeKind.Member, "«method»", "Place()", service.Key, service.Key, flow: placeFlow);
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, apiId, "Orders API", null, null);
    CodeNode[] nodes = { shop, sales, service, store, save, place };
    system.SetBuildUnitCode(OrdersId, apiId, new BuildUnitCode(DateTimeOffset.Now, null, nodes, Array.Empty<Integration>(), true));
    system.SetExternalPackages(new[] { package });
    OpenSystemApi api = new OpenSystemApi(openSystem, Adapters, new FakeDiskProbe());
    CodeOwnerRef owner = CodeOwnerRef.ForBuildUnit(OrdersId, apiId);
    MethodFlowRequest request = new MethodFlowRequest(CodeBoxRef.ForNode(owner, place.Key), Array.Empty<string>(), Array.Empty<string>(), true, false);

    // When
    MethodFlowDto flow = api.MethodFlowFor(request);

    // Then
    Assert.Equal("Place()", flow.Root.Name);
    Assert.Equal(new[] { "Save()", "Write()" }, flow.Root.Branches[0].Nodes.Select(node => node.Name));
    Assert.Equal(new[] { "Orders API › Shop.Sales.Store", "Json 1.0.0 › Json.Convert" }, flow.ClassBoxes.Select(box => box.Label));
    Assert.Equal(flow.ClassBoxes[0].Id, flow.Root.Branches[0].Nodes[0].ClassBoxId);
    Assert.Equal(new[] { "Orders API", "Shop", "Sales", "Service", "Place()" }, flow.Path.Select(crumb => crumb.Name));
  }

  [Fact]
  public void MethodFlowFor_Step_HasASpotAtItsLine()
  {
    // Given
    OpenSystemApi api = ApiWithPlaceUsingSave(out CodeOwnerRef owner, out CodeNode place, out _);
    MethodFlowRequest request = new MethodFlowRequest(CodeBoxRef.ForNode(owner, place.Key), Array.Empty<string>(), Array.Empty<string>(), true, false);

    // When
    MethodFlowDto flow = api.MethodFlowFor(request);

    // Then
    FlowNodeDto decision = flow.Root.Branches[0].Nodes[1];
    Assert.Equal(FlowNodeKind.Decision, decision.Kind);
    Assert.Equal(CodePath.Parse("Shop/Service.cs"), decision.Spot!.Path);
    Assert.Equal(14, decision.Spot.Line);
  }

  [Fact]
  public void MethodFlowFor_Step_SaysWhatKindOfStepItIs()
  {
    // Given
    OpenSystemApi api = ApiWithPlaceUsingSave(out CodeOwnerRef owner, out CodeNode place, out _);
    MethodFlowRequest request = new MethodFlowRequest(CodeBoxRef.ForNode(owner, place.Key), Array.Empty<string>(), Array.Empty<string>(), true, false);

    // When
    MethodFlowDto flow = api.MethodFlowFor(request);

    // Then
    Assert.Equal(FlowNodeKind.Decision, flow.Root.Branches[0].Nodes[1].StepKind);
    Assert.Null(flow.Root.StepKind);
  }

  [Fact]
  public void MethodFlowFor_Member_HasASpotAtItsDeclaration()
  {
    // Given
    OpenSystemApi api = ApiWithPlaceUsingSave(out CodeOwnerRef owner, out CodeNode place, out _);
    MethodFlowRequest request = new MethodFlowRequest(CodeBoxRef.ForNode(owner, place.Key), Array.Empty<string>(), Array.Empty<string>(), true, false);

    // When
    MethodFlowDto flow = api.MethodFlowFor(request);

    // Then
    FlowNodeDto save = flow.Root.Branches[0].Nodes[0];
    Assert.Equal(CodePath.Parse("Shop/Store.cs"), save.Spot!.Path);
    Assert.Equal(30, save.Spot.Line);
    Assert.Equal(CodePath.Parse("Shop/Service.cs"), flow.Root.Spot!.Path);
    Assert.Equal(12, flow.Root.Spot.Line);
  }

  // Service.Place(), at Shop/Service.cs line 12, uses Store.Save() (Shop/Store.cs line 30) on line
  // 13, then decides whether the order is valid on line 14.
  private static OpenSystemApi ApiWithPlaceUsingSave(out CodeOwnerRef owner, out CodeNode place, out CodeNode save)
  {
    OpenSystem openSystem = NewOpenSystem(null, null);
    SoftwareSystem system = openSystem.System;
    ItemId apiId = ItemId.Parse("api");
    CodeOwner apiOwner = CodeOwner.ForBuildUnit(OrdersId, apiId);
    CodeNode service = new CodeNode(CodeKey.Parse("T:Shop.Service"), CodeNodeKind.Type, "«class»", "Service", null, null);
    CodeNode store = new CodeNode(CodeKey.Parse("T:Shop.Store"), CodeNodeKind.Type, "«class»", "Store", null, null);
    MethodFlow saveFlow = new MethodFlow(new[] { FlowStep.ForExit("0", "return", 31) });
    save = new CodeNode(CodeKey.Parse("M:Shop.Store.Save"), CodeNodeKind.Member, "«method»", "Save()", store.Key, store.Key, new CodeSpot(CodePath.Parse("Shop/Store.cs"), 30), flow: saveFlow);
    FlowStep useSave = FlowStep.ForMemberUse("0", LinkEnd.ForCode(ItemKind.Member, apiOwner, save.Key), 13);
    FlowStep valid = new FlowStep("1", FlowNodeKind.Decision, null, "valid", null, 14, new[] { new FlowBranch("valid", Array.Empty<FlowStep>()) });
    MethodFlow placeFlow = new MethodFlow(new[] { useSave, valid });
    place = new CodeNode(CodeKey.Parse("M:Shop.Service.Place"), CodeNodeKind.Member, "«method»", "Place()", service.Key, service.Key, new CodeSpot(CodePath.Parse("Shop/Service.cs"), 12), flow: placeFlow);
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, apiId, "Orders API", null, null);
    system.SetBuildUnitCode(OrdersId, apiId, new BuildUnitCode(DateTimeOffset.Now, null, new[] { service, store, save, place }, Array.Empty<Integration>(), true));
    owner = CodeOwnerRef.ForBuildUnit(OrdersId, apiId);
    return new OpenSystemApi(openSystem, Adapters, new FakeDiskProbe());
  }

  [Fact]
  public void CodeMapFor_MemberWithFlow_HasFlowTrue()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(null, null);
    SoftwareSystem system = openSystem.System;
    ItemId apiId = ItemId.Parse("api");
    CodeNode type = new CodeNode(CodeKey.Parse("T:Shop.Order"), CodeNodeKind.Type, "«class»", "Order", null, null);
    MethodFlow flow = new MethodFlow(new[] { FlowStep.ForExit("0", "return", 3) });
    CodeNode place = new CodeNode(CodeKey.Parse("M:Shop.Order.Place"), CodeNodeKind.Member, "«method»", "Place()", type.Key, type.Key, flow: flow);
    CodeNode id = new CodeNode(CodeKey.Parse("P:Shop.Order.Id"), CodeNodeKind.Member, "«property»", "Id", type.Key, type.Key);
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, apiId, "Orders API", null, null);
    system.SetBuildUnitCode(OrdersId, apiId, new BuildUnitCode(DateTimeOffset.Now, null, new[] { type, place, id }, Array.Empty<Integration>(), true));
    OpenSystemApi api = new OpenSystemApi(openSystem, Adapters, new FakeDiskProbe());
    CodeOwnerRef owner = CodeOwnerRef.ForBuildUnit(OrdersId, apiId);
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForBox(CodeBoxRef.ForNode(owner, type.Key)), Array.Empty<CodeBoxRef>(), false);

    // When
    CodeMapDto map = api.CodeMapFor(request);

    // Then
    Assert.True(map.Boxes.Single(box => box.Name == "Place()").HasFlow);
    Assert.False(map.Boxes.Single(box => box.Name == "Id").HasFlow);
  }

  [Fact]
  public void CodeMapFor_AfterAChange_ShowsTheChange()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(null, null);
    openSystem.System.AddComponent(OrdersId, "Orders", null);
    OpenSystemApi api = new OpenSystemApi(openSystem, Adapters, new FakeDiskProbe());
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForComponent(OrdersId), Array.Empty<CodeBoxRef>(), false);
    CodeMapDto before = api.CodeMapFor(request);

    // When
    api.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    CodeMapDto after = api.CodeMapFor(request);

    // Then
    Assert.Empty(before.Boxes);
    CodeBoxDto box = Assert.Single(after.Boxes);
    Assert.Equal("Orders API", box.Name);
  }

  [Fact]
  public async Task CodeMapFor_FromAnotherThread_GivesTheSameMap()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(null, null);
    SoftwareSystem system = openSystem.System;
    ItemId apiId = ItemId.Parse("api");
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, apiId, "Orders API", null, null);
    CodeNode space = new CodeNode(CodeKey.Parse("N:Shop"), CodeNodeKind.Namespace, "«namespace»", "Shop", null, null);
    CodeNode type = new CodeNode(CodeKey.Parse("T:Shop.Order"), CodeNodeKind.Type, "«class»", "Order", space.Key, null);
    system.SetBuildUnitCode(OrdersId, apiId, new BuildUnitCode(DateTimeOffset.Now, null, new[] { space, type }, Array.Empty<Integration>()));
    OpenSystemApi api = new OpenSystemApi(openSystem, Adapters, new FakeDiskProbe());
    CodeOwnerRef owner = CodeOwnerRef.ForBuildUnit(OrdersId, apiId);
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForBox(CodeBoxRef.ForNode(owner, space.Key)), Array.Empty<CodeBoxRef>(), false);

    // When
    CodeMapDto onAnotherThread = await Task.Run(() => api.CodeMapFor(request));
    CodeMapDto onThisThread = api.CodeMapFor(request);

    // Then
    Assert.Equal(onThisThread.Boxes.Select(box => box.Ref), onAnotherThread.Boxes.Select(box => box.Ref));
    Assert.Equal(onThisThread.Path.Select(crumb => crumb.Name), onAnotherThread.Path.Select(crumb => crumb.Name));
  }

  [Fact]
  public void CodeMapFor_GivesEveryBoxItsSpot()
  {
    // Given
    string codeLocation = Path.GetFullPath("/code/shop");
    OpenSystem openSystem = NewOpenSystem(null, new MachineCodeLocation(codeLocation, null));
    SoftwareSystem system = openSystem.System;
    ItemId apiId = ItemId.Parse("api");
    CodePath orderFile = CodePath.Parse("src/Orders.Api/Order.cs");
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, apiId, "Orders API", null, CodePath.Parse("src/Orders.Api/Orders.Api.csproj"));
    CodeNode space = new CodeNode(CodeKey.Parse("N:Shop"), CodeNodeKind.Namespace, "«namespace»", "Shop", null, null);
    CodeNode type = new CodeNode(CodeKey.Parse("T:Shop.Order"), CodeNodeKind.Type, "«class»", "Order", space.Key, null, new CodeSpot(orderFile, 4));
    system.SetBuildUnitCode(OrdersId, apiId, new BuildUnitCode(DateTimeOffset.Now, null, new[] { space, type }, Array.Empty<Integration>()));
    FakeDiskProbe disk = new FakeDiskProbe();
    string orderFullPath = Path.Combine(codeLocation, "src", "Orders.Api", "Order.cs");
    disk.AddFile(orderFullPath);
    OpenSystemApi api = new OpenSystemApi(openSystem, Adapters, disk);
    CodeOwnerRef owner = CodeOwnerRef.ForBuildUnit(OrdersId, apiId);
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForBox(CodeBoxRef.ForNode(owner, space.Key)), Array.Empty<CodeBoxRef>(), false);

    // When
    CodeMapDto map = api.CodeMapFor(request);

    // Then
    Assert.Equal(new CodeSpotDto(Path.GetFullPath(orderFullPath), orderFile, 4, null), Assert.Single(map.Boxes).Spot);
  }

  [Fact]
  public void CodeMapFor_MapsATypesBaseTypes()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(null, null);
    SoftwareSystem system = openSystem.System;
    ItemId apiId = ItemId.Parse("api");
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, apiId, "Orders API", null, null);
    CodeOwner apiOwner = CodeOwner.ForBuildUnit(OrdersId, apiId);
    CodeNode space = new CodeNode(CodeKey.Parse("N:Shop"), CodeNodeKind.Namespace, "«namespace»", "Shop", null, null);
    CodeNode order = new CodeNode(CodeKey.Parse("T:Shop.Order"), CodeNodeKind.Type, "«class»", "Order", space.Key, null);
    CodeNode entity = new CodeNode(CodeKey.Parse("T:Shop.Entity"), CodeNodeKind.Type, "«class»", "Entity", space.Key, null);
    LinkEnd orderEnd = LinkEnd.ForCode(ItemKind.Type, apiOwner, order.Key);
    LinkEnd entityEnd = LinkEnd.ForCode(ItemKind.Type, apiOwner, entity.Key);
    Integration inherits = new Integration(orderEnd, IntegrationCatalog.DerivedId, entityEnd, IntegrationCatalog.BaseId, IntegrationCatalog.InheritsId);
    system.SetBuildUnitCode(OrdersId, apiId, new BuildUnitCode(DateTimeOffset.Now, null, new[] { space, order, entity }, new[] { inherits }));
    OpenSystemApi api = new OpenSystemApi(openSystem, Adapters, new FakeDiskProbe());
    CodeOwnerRef owner = CodeOwnerRef.ForBuildUnit(OrdersId, apiId);
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForBox(CodeBoxRef.ForNode(owner, space.Key)), Array.Empty<CodeBoxRef>(), false);

    // When
    CodeMapDto map = api.CodeMapFor(request);

    // Then
    CodeBoxDto orderBox = map.Boxes.Single(box => box.Name == "Order");
    Assert.Equal(new[] { "Entity" }, orderBox.BaseTypes!.Inherits);
    Assert.Empty(orderBox.BaseTypes.Implements);
    Assert.Null(map.Boxes.Single(box => box.Name == "Entity").BaseTypes);
    Assert.Equal(ArrowHeadStyle.Hollow, Assert.Single(map.Lines).ArrowHead);
  }

  [Fact]
  public void CodeMapFor_AfterChanged_ReadsNewContents()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(null, null);
    ItemId apiId = ItemId.Parse("api");
    openSystem.Apply(new AddComponentChange(OrdersId, "Orders", null));
    openSystem.Apply(new AddBuildUnitChange(OrdersId, apiId, "Orders API", null, null));
    OpenSystemApi api = new OpenSystemApi(openSystem, Adapters, new FakeDiskProbe());
    CodeOwnerRef owner = CodeOwnerRef.ForBuildUnit(OrdersId, apiId);
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForBox(CodeBoxRef.ForOwner(owner)), Array.Empty<CodeBoxRef>(), false);
    CodeMapDto before = api.CodeMapFor(request);
    CodeNode type = new CodeNode(CodeKey.Parse("T:Order"), CodeNodeKind.Type, "«class»", "Order", null, null);
    ReadOutcome outcome = ReadOutcome.Read(OrdersId, apiId, new[] { type }, Array.Empty<Integration>(), Array.Empty<LinkEnd>());

    // When
    openSystem.Apply(new GenerateCodeChange(Array.Empty<PlannedBuildUnit>(), new[] { outcome }, Array.Empty<ExternalPackage>(), DateTimeOffset.Now));
    CodeMapDto after = api.CodeMapFor(request);

    // Then
    Assert.Empty(before.Boxes);
    Assert.Single(after.Boxes);
  }

  [Fact]
  public void CodeMapFor_Component_SavedLineCarriesItsLink_AndMissingReferenceIsMapped()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(null, null);
    SoftwareSystem system = openSystem.System;
    ItemId apiId = ItemId.Parse("api");
    ItemId coreId = ItemId.Parse("core");
    ItemId jobsId = ItemId.Parse("jobs");
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, apiId, "Orders API", null, null);
    system.AddBuildUnit(OrdersId, coreId, "Orders Core", null, null);
    system.AddBuildUnit(OrdersId, jobsId, "Orders Jobs", null, null);
    LinkEnd apiEnd = LinkEnd.ForBuildUnit(OrdersId, apiId);
    LinkEnd coreEnd = LinkEnd.ForBuildUnit(OrdersId, coreId);
    system.AddIntegration(new Integration(apiEnd, IntegrationCatalog.SourceReferenceId, coreEnd, IntegrationCatalog.SourceCodeId, IntegrationCatalog.PackageReferenceId));
    CodeOwner jobsOwner = CodeOwner.ForBuildUnit(OrdersId, jobsId);
    CodeOwner coreOwner = CodeOwner.ForBuildUnit(OrdersId, coreId);
    CodeNode job = new CodeNode(CodeKey.Parse("T:Job"), CodeNodeKind.Type, "«class»", "Job", null, null);
    CodeNode store = new CodeNode(CodeKey.Parse("T:Store"), CodeNodeKind.Type, "«class»", "Store", null, null);
    Integration call = new Integration(LinkEnd.ForCode(ItemKind.Type, jobsOwner, job.Key), IntegrationCatalog.ReferenceId, LinkEnd.ForCode(ItemKind.Type, coreOwner, store.Key), IntegrationCatalog.TargetId, IntegrationCatalog.CallsId);
    system.SetBuildUnitCode(OrdersId, coreId, new BuildUnitCode(DateTimeOffset.Now, null, new[] { store }, Array.Empty<Integration>()));
    system.SetBuildUnitCode(OrdersId, jobsId, new BuildUnitCode(DateTimeOffset.Now, null, new[] { job }, new[] { call }));
    OpenSystemApi api = new OpenSystemApi(openSystem, Adapters, new FakeDiskProbe());
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForComponent(OrdersId), Array.Empty<CodeBoxRef>(), false);

    // When
    CodeMapDto map = api.CodeMapFor(request);

    // Then
    Assert.All(map.Boxes, box => Assert.Equal(ScopeDistance.InScope, box.Distance));
    CodeLineDto saved = Assert.Single(map.Lines, line => line.Link is not null);
    Assert.Equal(LinkEndRef.ForBuildUnit(OrdersId, apiId), saved.Link!.Value.Source);
    Assert.Equal(new LinkPointNamesDto("source reference", "source code"), saved.LinkPoints);
    Assert.False(saved.IsMissingReference);
    CodeLineDto missing = Assert.Single(map.Lines, line => line.Link is null);
    Assert.True(missing.IsMissingReference);
    Assert.Equal("package reference", missing.PatternName);
    PatternCountDto references = Assert.Single(missing.Breakdown!);
    Assert.Equal("references", references.PatternName);
    Assert.Equal(new[] { new PatternCountDto("calls", 1) }, references.Parts);
  }

  [Fact]
  public void CodeMapFor_RolledUpLine_HasItsPatternNameAndIsRollUp()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(null, null);
    SoftwareSystem system = openSystem.System;
    ItemId apiId = ItemId.Parse("api");
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, apiId, "Orders API", null, null);
    CodeOwner owner = CodeOwner.ForBuildUnit(OrdersId, apiId);
    CodeNode a = new CodeNode(CodeKey.Parse("T:A"), CodeNodeKind.Type, "«class»", "A", null, null);
    CodeNode run = new CodeNode(CodeKey.Parse("M:A.Run"), CodeNodeKind.Member, "«method»", "Run()", a.Key, a.Key);
    CodeNode b = new CodeNode(CodeKey.Parse("T:B"), CodeNodeKind.Type, "«class»", "B", null, null);
    CodeNode one = new CodeNode(CodeKey.Parse("M:B.One"), CodeNodeKind.Member, "«method»", "One()", b.Key, b.Key);
    CodeNode two = new CodeNode(CodeKey.Parse("M:B.Two"), CodeNodeKind.Member, "«method»", "Two()", b.Key, b.Key);
    Integration[] calls =
    {
      new Integration(LinkEnd.ForCode(ItemKind.Member, owner, run.Key), IntegrationCatalog.ReferenceId, LinkEnd.ForCode(ItemKind.Member, owner, one.Key), IntegrationCatalog.TargetId, IntegrationCatalog.CallsId),
      new Integration(LinkEnd.ForCode(ItemKind.Member, owner, run.Key), IntegrationCatalog.ReferenceId, LinkEnd.ForCode(ItemKind.Member, owner, two.Key), IntegrationCatalog.TargetId, IntegrationCatalog.CallsId),
    };
    system.SetBuildUnitCode(OrdersId, apiId, new BuildUnitCode(DateTimeOffset.Now, null, new[] { a, run, b, one, two }, calls));
    OpenSystemApi api = new OpenSystemApi(openSystem, Adapters, new FakeDiskProbe());
    CodeOwnerRef ownerRef = CodeOwnerRef.ForBuildUnit(OrdersId, apiId);
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForBox(CodeBoxRef.ForOwner(ownerRef)), Array.Empty<CodeBoxRef>(), false);

    // When
    CodeMapDto map = api.CodeMapFor(request);

    // Then
    CodeLineDto line = Assert.Single(map.Lines);
    Assert.Equal(CodeBoxRef.ForNode(ownerRef, a.Key), line.From);
    Assert.Equal(CodeBoxRef.ForNode(ownerRef, b.Key), line.To);
    Assert.Equal("references", line.PatternName);
    Assert.True(line.IsRollUp);
    Assert.Equal(ArrowHeadStyle.Open, line.ArrowHead);
    Assert.Equal(2, line.Count);
    Assert.Equal(new[] { new PatternCountDto("calls", 2) }, line.Breakdown);
    Assert.Empty(line.Breakdown![0].Parts);
    Assert.Null(line.Mismatch);
  }

  [Fact]
  public void SourcePointsOn_Type_GivesReferenceDerivedType()
  {
    // Given
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(null, null), Adapters, new FakeDiskProbe());

    // When
    IReadOnlyList<SourcePointDto> points = api.SourcePointsOn(ItemKind.Type);

    // Then
    Assert.Equal(new[] { "reference", "derived", "type" }, points.Select(point => point.Id.Value));
    Assert.Equal(new[] { IntegrationIcon.Call, IntegrationIcon.Inherits, IntegrationIcon.Implements }, points.Select(point => point.Icon));
  }

  [Fact]
  public void CodeMapFor_WithFolderGrouping_ShowsFolders()
  {
    // Given
    OpenSystemApi api = ApiWithOrderInShopFile(out CodeOwnerRef owner, out CodeNode file);
    CodeBoxRef ownerBox = CodeBoxRef.ForOwner(owner);
    CodeScopeRef scope = CodeScopeRef.ForBox(ownerBox);
    CodeBoxRef[] noOpenBoxes = Array.Empty<CodeBoxRef>();
    CodeMapRequest request = new CodeMapRequest(scope, noOpenBoxes, false, Grouping: CodeGrouping.Folder);

    // When
    CodeMapDto map = api.CodeMapFor(request);

    // Then
    Assert.False(api.HasUnsavedChanges);
    CodeBoxDto box = Assert.Single(map.Boxes);
    Assert.Equal(file.Key, box.Ref.Key);
  }

  [Fact]
  public void MethodFlowFor_WithFolderGrouping_CrumbsGoThroughFolders()
  {
    // Given
    FlowStep exit = FlowStep.ForExit("0", "return", 10);
    MethodFlow saveFlow = new MethodFlow(new[] { exit });
    CodeKey saveKey = CodeKey.Parse("M:Shop.Order.Save");
    CodeNode save = new CodeNode(saveKey, CodeNodeKind.Member, "«method»", "Save()", OrderTypeKey, OrderTypeKey, flow: saveFlow);
    OpenSystemApi api = ApiWithOrderInShopFile(out CodeOwnerRef owner, out _, save);
    CodeBoxRef member = CodeBoxRef.ForNode(owner, save.Key);
    MethodFlowRequest request = new MethodFlowRequest(member, Array.Empty<string>(), Array.Empty<string>(), true, false, Grouping: CodeGrouping.Folder);

    // When
    MethodFlowDto flow = api.MethodFlowFor(request);

    // Then
    IEnumerable<string> crumbNames = flow.Path.Select(crumb => crumb.Name);
    Assert.Equal(new[] { "Orders API", "Order.cs", "Order", "Save()" }, crumbNames);
  }

  // The Orders API holds type Shop.Order, in namespace Shop and file Order.cs, plus any members
  // given, which read as having flows.
  private static OpenSystemApi ApiWithOrderInShopFile(out CodeOwnerRef owner, out CodeNode file, params CodeNode[] members)
  {
    OpenSystem openSystem = NewOpenSystem(null, null);
    SoftwareSystem system = openSystem.System;
    ItemId apiId = ItemId.Parse("api");
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, apiId, "Orders API", null, null);

    CodeKey spaceKey = CodeKey.Parse("N:Shop");
    CodeKey fileKey = CodeKey.Parse("file:Order.cs");
    CodeNode space = new CodeNode(spaceKey, CodeNodeKind.Namespace, "«namespace»", "Shop", null, null);
    file = new CodeNode(fileKey, CodeNodeKind.File, "«file»", "Order.cs", null, null);
    CodeNode type = new CodeNode(OrderTypeKey, CodeNodeKind.Type, "«class»", "Order", space.Key, file.Key);
    CodeNode[] nodes = new[] { space, file, type }.Concat(members).ToArray();
    bool hasFlows = members.Length > 0;
    BuildUnitCode code = new BuildUnitCode(DateTimeOffset.Now, null, nodes, Array.Empty<Integration>(), hasFlows);
    system.SetBuildUnitCode(OrdersId, apiId, code);

    owner = CodeOwnerRef.ForBuildUnit(OrdersId, apiId);
    return new OpenSystemApi(openSystem, Adapters, new FakeDiskProbe());
  }

  [Fact]
  public async Task RefreshAllCode_RunsAndRaisesChangedOnce()
  {
    // Given
    string codeLocation = Path.GetFullPath("/code/shop");
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    adapter.Script(Path.Combine(codeLocation, "Api.csproj"), new CodeReadResult(Array.Empty<CodeNodeInfo>(), Array.Empty<CodeLinkInfo>(), Array.Empty<string>(), Array.Empty<CodePackageInfo>(), null));
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(null, new MachineCodeLocation(codeLocation, null)), new ICodeAdapter[] { adapter }, new FakeDiskProbe());
    api.AddComponent(OrdersId, "Orders", null);
    api.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, CodePath.Parse("Api.csproj"), adapter.Id);
    int changedCount = 0;
    api.Changed += (sender, args) => changedCount++;

    // When
    await api.RefreshAllCode(new RecordingProgress<GenerationProgressDto>());

    // Then
    Assert.Equal(1, changedCount);
    Assert.NotNull(api.Current.LastRefreshedAt);
    Assert.True(api.Current.Components[0].BuildUnits[0].HasCode);
  }

  [Fact]
  public void IntegrationPatterns_ListsTheBuiltInCatalogsPatterns()
  {
    // Given
    OpenSystemApi api = new OpenSystemApi(NewOpenSystem(null, null), Adapters, new FakeDiskProbe());

    // When
    IReadOnlyList<IntegrationPatternDto> patterns = api.IntegrationPatterns;

    // Then
    Assert.Equal(
      new[] { "package reference", "calls out to", "calls", "inherits", "implements", "references", "references code in", "depends on", "results in calls to" },
      patterns.Select(pattern => pattern.Name));
    Assert.Equal(ItemId.Parse("calls"), patterns[2].Id);
  }

  [Fact]
  public void Find_GivesEachMatchWithItsContextKindPlaceAndWhereToGo()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(null, null);
    SoftwareSystem system = openSystem.System;
    ItemId apiId = ItemId.Parse("api");
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, apiId, "Orders API", null, null);
    CodeNode store = new CodeNode(CodeKey.Parse("T:Store"), CodeNodeKind.Type, "«class»", "Store", null, null);
    system.SetBuildUnitCode(OrdersId, apiId, new BuildUnitCode(DateTimeOffset.Now, null, new[] { store }, Array.Empty<Integration>()));
    OpenSystemApi api = new OpenSystemApi(openSystem, Adapters, new FakeDiskProbe());
    CodeScopeRef componentLevel = CodeScopeRef.ForComponent(OrdersId);

    // When
    IReadOnlyList<FoundItemDto> found = api.Find(new FindRequest("st", componentLevel, false));

    // Then
    FoundItemDto item = Assert.Single(found);
    CodeOwnerRef owner = CodeOwnerRef.ForBuildUnit(OrdersId, apiId);
    Assert.Equal("Store", item.Name);
    Assert.Equal("«class»", item.KindLabel);
    Assert.Equal(new[] { "Orders", "Orders API" }, item.Context);
    Assert.Equal(FoundPlace.InsideCurrentLevel, item.Place);
    Assert.Equal(CodeScopeRef.ForBox(CodeBoxRef.ForOwner(owner)), item.Level);
    Assert.Equal(CodeBoxRef.ForNode(owner, store.Key), item.Box);
    Assert.Null(item.ItemId);
  }

  [Fact]
  public void CodeMapFor_System_GivesLinesBetweenComponentsBoxes()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(null, null);
    SoftwareSystem system = openSystem.System;
    ItemId billingId = ItemId.Parse("billing");
    ItemId apiId = ItemId.Parse("api");
    ItemId sharedId = ItemId.Parse("shared");
    system.AddComponent(OrdersId, "Orders", null);
    system.AddComponent(billingId, "Billing", null);
    system.AddBuildUnit(OrdersId, apiId, "Orders API", null, null);
    system.AddBuildUnit(billingId, sharedId, "Shared", null, null);
    CodeNode a = new CodeNode(CodeKey.Parse("T:A"), CodeNodeKind.Type, "«class»", "A", null, null);
    CodeNode money = new CodeNode(CodeKey.Parse("T:Money"), CodeNodeKind.Type, "«class»", "Money", null, null);
    LinkEnd source = LinkEnd.ForCode(ItemKind.Type, CodeOwner.ForBuildUnit(OrdersId, apiId), a.Key);
    LinkEnd target = LinkEnd.ForCode(ItemKind.Type, CodeOwner.ForBuildUnit(billingId, sharedId), money.Key);
    Integration call = new Integration(source, IntegrationCatalog.ReferenceId, target, IntegrationCatalog.TargetId, IntegrationCatalog.CallsId);
    system.SetBuildUnitCode(billingId, sharedId, new BuildUnitCode(DateTimeOffset.Now, null, new[] { money }, Array.Empty<Integration>()));
    system.SetBuildUnitCode(OrdersId, apiId, new BuildUnitCode(DateTimeOffset.Now, null, new[] { a }, new[] { call }));
    OpenSystemApi api = new OpenSystemApi(openSystem, Adapters, new FakeDiskProbe());

    // When
    CodeMapDto map = api.CodeMapFor(new CodeMapRequest(CodeScopeRef.ForSystem(), Array.Empty<CodeBoxRef>(), false));

    // Then
    CodeLineDto line = Assert.Single(map.Lines);
    Assert.Equal(CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(OrdersId)), line.From);
    Assert.Equal(CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(billingId)), line.To);
    Assert.Equal("references code in", line.PatternName);
    Assert.True(line.IsRollUp);
  }

  [Fact]
  public void CodeMapFor_OtherBuildUnitsHidden_PassesItToTheBuilder()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(null, null);
    SoftwareSystem system = openSystem.System;
    ItemId apiId = ItemId.Parse("api");
    ItemId coreId = ItemId.Parse("core");
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, apiId, "Orders API", null, null);
    system.AddBuildUnit(OrdersId, coreId, "Orders Core", null, null);
    CodeNode a = new CodeNode(CodeKey.Parse("T:A"), CodeNodeKind.Type, "«class»", "A", null, null);
    CodeNode store = new CodeNode(CodeKey.Parse("T:Store"), CodeNodeKind.Type, "«class»", "Store", null, null);
    LinkEnd source = LinkEnd.ForCode(ItemKind.Type, CodeOwner.ForBuildUnit(OrdersId, apiId), a.Key);
    LinkEnd target = LinkEnd.ForCode(ItemKind.Type, CodeOwner.ForBuildUnit(OrdersId, coreId), store.Key);
    Integration call = new Integration(source, IntegrationCatalog.ReferenceId, target, IntegrationCatalog.TargetId, IntegrationCatalog.CallsId);
    system.SetBuildUnitCode(OrdersId, coreId, new BuildUnitCode(DateTimeOffset.Now, null, new[] { store }, Array.Empty<Integration>()));
    system.SetBuildUnitCode(OrdersId, apiId, new BuildUnitCode(DateTimeOffset.Now, null, new[] { a }, new[] { call }));
    OpenSystemApi api = new OpenSystemApi(openSystem, Adapters, new FakeDiskProbe());
    CodeScopeRef scope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, apiId)));

    // When
    CodeMapDto shown = api.CodeMapFor(new CodeMapRequest(scope, Array.Empty<CodeBoxRef>(), false));
    CodeMapDto hidden = api.CodeMapFor(new CodeMapRequest(scope, Array.Empty<CodeBoxRef>(), false, ShowsOtherBuildUnits: false));

    // Then
    Assert.Single(shown.Lines);
    Assert.Empty(hidden.Lines);
  }

  [Fact]
  public void CodeMapFor_ExternalPackagesHidden_PassesItToTheBuilder()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(null, null);
    SoftwareSystem system = openSystem.System;
    ItemId apiId = ItemId.Parse("api");
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, apiId, "Orders API", null, null);
    CodeOwner owner = CodeOwner.ForBuildUnit(OrdersId, apiId);
    CodeNode a = new CodeNode(CodeKey.Parse("T:A"), CodeNodeKind.Type, "«class»", "A", null, null);
    LinkEnd source = LinkEnd.ForCode(ItemKind.Type, owner, a.Key);
    LinkEnd target = LinkEnd.ForCode(ItemKind.Type, CodeOwner.ForPackage("json@1.0.0"), CodeKey.Parse("T:Json.Convert"));
    Integration call = new Integration(source, IntegrationCatalog.ReferenceId, target, IntegrationCatalog.TargetId, IntegrationCatalog.CallsId);
    system.SetBuildUnitCode(OrdersId, apiId, new BuildUnitCode(DateTimeOffset.Now, null, new[] { a }, new[] { call }));
    CodeNode convert = new CodeNode(CodeKey.Parse("T:Json.Convert"), CodeNodeKind.Type, "«class»", "Convert", null, null);
    system.SetExternalPackages(new[] { new ExternalPackage("Json", "1.0.0", false, new[] { convert }) });
    OpenSystemApi api = new OpenSystemApi(openSystem, Adapters, new FakeDiskProbe());
    CodeScopeRef scope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, apiId)));

    // When
    CodeMapDto shown = api.CodeMapFor(new CodeMapRequest(scope, Array.Empty<CodeBoxRef>(), false));
    CodeMapDto hidden = api.CodeMapFor(new CodeMapRequest(scope, Array.Empty<CodeBoxRef>(), false, false));

    // Then
    Assert.Single(shown.Lines);
    Assert.Empty(hidden.Lines);
  }

  [Fact]
  public void AddPackageGroup_AppliesTheChangeAndCurrentListsTheGroup()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(Path.GetFullPath("/systems/shop"), null);
    openSystem.System.SetExternalPackages(new[]
    {
      new ExternalPackage("Serilog", "3.1.0", false, Array.Empty<CodeNode>()),
      new ExternalPackage("NLog", "5.2.0", false, Array.Empty<CodeNode>()),
    });
    OpenSystemApi api = new OpenSystemApi(openSystem, Adapters, new FakeDiskProbe());
    ItemId loggingId = ItemId.Parse("logging");

    // When
    api.AddPackageGroup(loggingId, "Logging", "Log writers", new[] { "Serilog", "NLog" }, CodeScopeRef.ForSystem());

    // Then
    PackageGroupDto group = Assert.Single(api.Current.PackageGroups);
    Assert.Equal(loggingId, group.Id);
    Assert.Equal("Logging", group.Name);
    Assert.Equal(new[] { "Serilog", "NLog" }, group.PackageNames);
    Assert.Equal(MapLevelKey.ForSystem(), openSystem.System.PackageGroups[0].Home);
    Assert.True(api.HasUnsavedChanges);
  }
}
