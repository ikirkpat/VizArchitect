using VizArchitect.CodePort;
using VizArchitect.Core.Api;
using VizArchitect.Core.ApiAdapters;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Core.Tests.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.ApiAdapters;

public class OpenSystemApiRegionTests
{
  private const string FolderPath = "/systems/shop";
  private static readonly ItemId DomainId = ItemId.Parse("domain");
  private static readonly ItemId UiId = ItemId.Parse("ui");
  private static readonly CodeOwnerRef WebRef = CodeOwnerRef.ForBuildUnit(CodeMoveSystems.OrdersId, CodeMoveSystems.WebId);
  private static readonly RegionPlaceDto[] NoPlaces = Array.Empty<RegionPlaceDto>();
  private static readonly CodeScopeRef SystemLevel = CodeScopeRef.ForSystem();

  [Fact]
  public void AddRegion_WithNoColor_PicksOneUnusedOnThatLevel()
  {
    // Given
    OpenSystemApi api = NewApi(new FakeEditLockStore());
    foreach (RegionColor pastel in api.RegionPastels.Skip(1))
    {
      ItemId id = ItemId.Parse("region-" + pastel.Value[1..].ToLowerInvariant());
      AddCircle(api, id, id.Value, pastel, SystemLevel);
    }

    AddCircle(api, ItemId.Parse("elsewhere"), "Elsewhere", api.RegionPastels[0], CodeScopeRef.ForWorld());

    // When
    RegionColor suggested = api.RegionColorFor(SystemLevel);
    AddCircle(api, DomainId, "Domain", null, SystemLevel);

    // Then
    Assert.Equal(api.RegionPastels[0], suggested);
    Assert.Equal(api.RegionPastels[0], api.Current.Regions.Single(region => region.Id == DomainId).Color);
  }

  [Fact]
  public void AddRegion_WithAnArrangement_PutsItThereOnThatLevel()
  {
    // Given
    OpenSystemApi api = NewApi(new FakeEditLockStore());
    RegionArrangementDto arrangement = new RegionArrangementDto(X: 120, Y: -40);

    // When
    api.AddRegion(DomainId, "Domain", null, RegionShape.Circle, false, null, null, null, SystemLevel, arrangement);

    // Then
    RegionPlacementOnLevelDto level = Assert.Single(Assert.Single(api.Current.Regions).Levels);
    Assert.Equal(new RegionPlacementOnLevelDto(SystemLevel, arrangement, null), level);
  }

  [Fact]
  public void CodeMapFor_TheWorldWithRegions_GivesARegionItsLook()
  {
    // Given
    OpenSystemApi api = NewApi(new FakeEditLockStore());
    RegionColor color = RegionColor.Parse("#A8DDB5");
    RegionArrangementDto arrangement = new RegionArrangementDto(X: 120, Y: -40);
    api.AddRegion(DomainId, "Domain", null, RegionShape.Hexagon, true, color, null, null, CodeScopeRef.ForWorld(), arrangement);

    // When
    CodeMapDto map = api.CodeMapFor(new CodeMapRequest(CodeScopeRef.ForWorld(), Array.Empty<CodeBoxRef>(), false, ShowsRegions: true));

    // Then
    CodeBoxDto region = Assert.Single(map.Boxes, box => box.Ref == CodeBoxRef.ForOwner(CodeOwnerRef.ForRegion(DomainId)));
    Assert.Equal(new RegionLookDto(RegionShape.Hexagon, true, color, arrangement, null, null), region.Region);
    Assert.Contains(map.Boxes, box => box.Ref == CodeBoxRef.ForOwner(CodeOwnerRef.ForSystem(api.Current.Id)));
  }

  [Fact]
  public void AddRegion_RaisesChangedWithAnAddedSummary()
  {
    // Given
    OpenSystemApi api = NewApi(new FakeEditLockStore());
    List<ChangeSummaryDto?> summaries = new List<ChangeSummaryDto?>();
    api.Changed += (sender, args) => summaries.Add(args.Summary);

    // When
    AddCircle(api, DomainId, "Domain", null, SystemLevel);

    // Then
    ChangeSummaryDto summary = Assert.Single(summaries)!;
    Assert.Equal(ChangeAction.Added, summary.Action);
    Assert.Equal(ItemKind.Region, summary.ItemKind);
    Assert.Equal(new[] { "Domain" }, summary.ItemNames);
  }

  [Fact]
  public void AddRegion_WithoutTheEditLock_ThrowsAndChangesNothing()
  {
    // Given
    FakeEditLockStore lockStore = new FakeEditLockStore();
    DateTimeOffset now = FakeClock.AtTen().Now;
    lockStore.Put(FolderPath, new EditLockRecord(EditLockRecord.SessionHolder, "session-1", "build-box", now, now));
    OpenSystemApi api = NewApi(lockStore);

    // When / Then
    Assert.Throws<EditLockedException>(() => AddCircle(api, DomainId, "Domain", null, SystemLevel));
    Assert.Empty(api.Current.Regions);
    Assert.False(api.HasUnsavedChanges);
  }

  [Fact]
  public async Task AddRegion_ThenSave_WritesItsFile()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    OpenSystemApi api = NewApi(new FakeEditLockStore(), store);
    AddCircle(api, DomainId, "Domain", null, SystemLevel);

    // When
    await api.Save(null);

    // Then
    Assert.Contains(ItemRef.ForRegion(DomainId), store.SaveCalls.Single().FilesToWrite);
  }

  private static void AddCircle(OpenSystemApi api, ItemId id, string name, RegionColor? color, CodeScopeRef level)
  {
    api.AddRegion(id, name, null, RegionShape.Circle, false, color, null, null, level, null);
  }

  private static OpenSystemApi NewApi(FakeEditLockStore lockStore, FakeSystemFolderStore? store = null, SoftwareSystem? shop = null)
  {
    SoftwareSystem system = shop ?? new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    OpenSystemPorts ports = CorePorts.With(store ?? new FakeSystemFolderStore(), new FakeCodeLocationSettings(), lockStore, FakeClock.AtTen());
    OpenSystem openSystem = new OpenSystem(system, FolderPath, ports, Editor.Desktop());

    return new OpenSystemApi(openSystem, Array.Empty<ICodeAdapter>(), new FakeDiskProbe());
  }

  [Fact]
  public void MoveToRegionCheckFor_GivesTheReasonOrWhatWouldBeDropped()
  {
    // Given
    OpenSystemApi api = ShopApiWithRegions(out _);
    CodeBoxRef page = CodeBoxRef.ForNode(WebRef, CodeMoveSystems.Page);
    api.MoveToRegion(new[] { page }, UiId, SystemLevel, NoPlaces);

    // When
    MoveToRegionCheckDto allowed = api.MoveToRegionCheckFor(new[] { CodeBoxRef.ForOwner(WebRef) }, DomainId);
    MoveToRegionCheckDto refused = api.MoveToRegionCheckFor(new[] { CodeBoxRef.ForNode(WebRef, CodeMoveSystems.Show) }, DomainId);

    // Then
    Assert.Null(allowed.RefusedReason);
    Assert.Equal(new[] { new PlacementDto(page, "Page", "«class»", UiId, "ui", true) }, allowed.PlacementsDropped);
    Assert.Empty(allowed.ConnectionsDropped);
    Assert.Contains("\"Page\"", refused.RefusedReason);
    Assert.Empty(refused.PlacementsDropped);
  }

  [Fact]
  public void RegionTargetsFor_GivesAReasonOrNoneForEveryRegion()
  {
    // Given
    OpenSystemApi api = ShopApiWithRegions(out _);
    CodeBoxRef domain = CodeBoxRef.ForOwner(CodeOwnerRef.ForRegion(DomainId));

    // When
    RegionTargetsDto targets = api.RegionTargetsFor(new[] { domain });

    // Then
    Assert.Equal(new[] { UiId, DomainId }, targets.RefusedReasons.Keys);
    Assert.Null(targets.RefusedReasons[UiId]);
    Assert.NotNull(targets.RefusedReasons[DomainId]);
  }

  [Fact]
  public async Task MoveToRegion_SeveralItems_IsOneChange()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    OpenSystemApi api = ShopApiWithRegions(out _, store);
    await api.Save(null);
    List<ChangeSummaryDto?> summaries = new List<ChangeSummaryDto?>();
    api.Changed += (sender, args) => summaries.Add(args.Summary);
    CodeBoxRef[] items = { CodeBoxRef.ForOwner(WebRef), CodeBoxRef.ForOwner(CodeOwnerRef.ForRegion(UiId)) };
    RegionPlaceDto place = new RegionPlaceDto(UiId, new RegionArrangementDto(X: 3, Y: 4));

    // When
    api.MoveToRegion(items, DomainId, SystemLevel, new[] { place });
    await api.Save(null);

    // Then
    ChangeSummaryDto summary = summaries.First()!;
    Assert.Equal(ChangeAction.PlacedInRegion, summary.Action);
    Assert.Equal(new[] { "Web", "ui" }, summary.ItemNames);
    Assert.Equal("domain", summary.TargetName);
    Assert.Equal(
      new[] { ItemRef.ForRegion(UiId), ItemRef.ForRegion(DomainId) },
      store.SaveCalls.Last().FilesToWrite.Where(file => file != ItemRef.TheSystem));
    RegionDto ui = api.Current.Regions.Single(region => region.Id == UiId);
    Assert.Equal(DomainId, ui.ParentId);
    Assert.Equal(place.Arrangement, Assert.Single(ui.Levels).Arrangement);
  }

  [Fact]
  public void MovingAPlacedNodeIntoAParentInARegion_DropsWhatPlacementsDroppedByMoveListed()
  {
    // Given
    OpenSystemApi api = ShopApiWithRegions(out SoftwareSystem system);
    ExternalPackage yaml = new ExternalPackage("Yaml", "2.0.0", false, Array.Empty<CodeNode>());
    system.SetExternalPackages(system.ExternalPackages.Append(yaml).ToList());
    CodeBoxRef billing = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(CodeMoveSystems.BillingId));
    CodeBoxRef formats = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackageGroup(ItemId.Parse("formats")));
    CodeBoxRef web = CodeBoxRef.ForOwner(WebRef);
    CodeBoxRef json = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage("json@1.0.0"));
    api.AddPackageGroup(ItemId.Parse("formats"), "Formats", null, new[] { "Yaml" }, null);
    api.MoveToRegion(new[] { web, json }, UiId, SystemLevel, NoPlaces);
    api.MoveToRegion(new[] { billing, formats }, DomainId, SystemLevel, NoPlaces);

    // When
    IReadOnlyList<PlacementDto> droppedByUnitMove = api.PlacementsDroppedByMove(new[] { web }, billing);
    IReadOnlyList<PlacementDto> droppedByJoin = api.PlacementsDroppedByMove(new[] { json }, formats);
    api.MoveBuildUnits(new[] { WebRef.BuildUnit!.Value }, CodeMoveSystems.BillingId);
    api.MovePackagesToGroup(new[] { "Json" }, ItemId.Parse("formats"), null);

    // Then
    Assert.Equal(new[] { web }, droppedByUnitMove.Select(placement => placement.Node));
    Assert.Equal(new[] { json }, droppedByJoin.Select(placement => placement.Node));
    Assert.Empty(api.Current.Regions.Single(region => region.Id == UiId).Placements);
  }

  // The shop with code, and two regions: ui and domain.
  private static OpenSystemApi ShopApiWithRegions(out SoftwareSystem system, FakeSystemFolderStore? store = null)
  {
    system = CodeMoveSystems.Shop();
    OpenSystemApi api = NewApi(new FakeEditLockStore(), store, system);
    AddCircle(api, UiId, "ui", null, SystemLevel);
    AddCircle(api, DomainId, "domain", null, SystemLevel);
    return api;
  }

  [Fact]
  public async Task ArrangeRegions_SeveralRegions_IsOneChange()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    OpenSystemApi api = ShopApiWithRegions(out _, store);
    await api.Save(null);
    List<ChangeSummaryDto?> summaries = new List<ChangeSummaryDto?>();
    api.Changed += (sender, args) => summaries.Add(args.Summary);
    RegionPlaceDto ui = new RegionPlaceDto(UiId, new RegionArrangementDto(X: 3, Y: 4, Rotation: 45));
    RegionPlaceDto domain = new RegionPlaceDto(DomainId, new RegionArrangementDto(Width: 300, Height: 200));

    // When
    api.ArrangeRegions(SystemLevel, new[] { ui, domain });
    int changes = summaries.Count;
    await api.Save(null);

    // Then
    Assert.Equal(1, changes);
    Assert.Equal(ChangeAction.Arranged, summaries[0]!.Action);
    Assert.Equal(new[] { "ui", "domain" }, summaries[0]!.ItemNames);
    Assert.Equal(ui.Arrangement, Assert.Single(RegionIn(api, UiId).Levels).Arrangement);
    Assert.Equal(domain.Arrangement, Assert.Single(RegionIn(api, DomainId).Levels).Arrangement);
    Assert.Equal(
      new[] { ItemRef.ForRegion(UiId), ItemRef.ForRegion(DomainId) },
      store.SaveCalls.Last().FilesToWrite.Where(file => file != ItemRef.TheSystem));
  }

  [Fact]
  public void SurroundCheckFor_ListsConnectionsToTheOuterOnesParent()
  {
    // Given
    OpenSystemApi api = ShopApiWithRegions(out _);
    ItemId ringId = AddRing(api, DomainId);
    ConnectRegions(api, UiId, DomainId);
    ConnectRegions(api, UiId, ringId);

    // When
    MoveToRegionCheckDto check = api.SurroundCheckFor(UiId, ringId);
    api.SurroundRegion(UiId, ringId, SystemLevel, NoPlaces);

    // Then
    Assert.Null(check.RefusedReason);
    Assert.Equal(DomainId, Assert.Single(check.ConnectionsDropped).Link.Target.Id);
    Assert.Equal(ringId, Assert.Single(api.Current.Integrations.Where(link => link.Link.Source.Kind == ItemKind.Region)).Link.Target.Id);
    Assert.NotNull(api.SurroundCheckFor(DomainId, UiId).RefusedReason);
  }

  [Fact]
  public void RegionTargetsFor_GivesAReasonOrNoneForEveryMiddle()
  {
    // Given
    OpenSystemApi api = ShopApiWithRegions(out _);
    ItemId ringId = AddRing(api, null);

    // When
    RegionTargetsDto forRegion = api.RegionTargetsFor(new[] { CodeBoxRef.ForOwner(CodeOwnerRef.ForRegion(UiId)) });
    RegionTargetsDto forRing = api.RegionTargetsFor(new[] { CodeBoxRef.ForOwner(CodeOwnerRef.ForRegion(ringId)) });
    RegionTargetsDto forNode = api.RegionTargetsFor(new[] { CodeBoxRef.ForOwner(WebRef) });

    // Then
    Assert.Equal(new[] { ringId }, forRegion.MiddleRefusedReasons.Keys);
    Assert.Null(forRegion.MiddleRefusedReasons[ringId]);
    Assert.NotNull(forRing.MiddleRefusedReasons[ringId]);
    Assert.NotNull(forNode.MiddleRefusedReasons[ringId]);
  }

  [Fact]
  public void AddRegion_InAMiddle_IsOneChange()
  {
    // Given
    OpenSystemApi api = ShopApiWithRegions(out _);
    ItemId ringId = AddRing(api, null);
    ItemId coreId = ItemId.Parse("core");
    int changes = 0;
    api.Changed += (sender, args) => changes++;

    // When
    api.AddRegion(coreId, "Core", null, RegionShape.Circle, false, null, null, ringId, SystemLevel, null);

    // Then
    Assert.Equal(1, changes);
    Assert.Equal(ringId, RegionIn(api, coreId).SurroundedById);
    Assert.Throws<DomainRuleException>(() => api.AddRegion(ItemId.Parse("two"), "Two", null, RegionShape.Circle, false, null, null, ringId, SystemLevel, null));
    Assert.Throws<DomainRuleException>(() => api.AddRegion(ItemId.Parse("two"), "Two", null, RegionShape.Circle, false, null, UiId, ringId, SystemLevel, null));
    Assert.DoesNotContain(api.Current.Regions, region => region.Id == ItemId.Parse("two"));
  }

  [Fact]
  public void ShareRegionEqually_SharesBetweenTheOnesNamed()
  {
    // Given
    OpenSystemApi api = ShopApiWithRegions(out _);
    ItemId[] parts = { ItemId.Parse("part-1"), ItemId.Parse("part-2"), ItemId.Parse("part-3") };
    foreach (ItemId part in parts)
    {
      api.AddSubRegion(part, part.Value, null, null, DomainId, SystemLevel);
    }

    // When
    api.ShareRegionEqually(DomainId, SystemLevel, parts.Take(2).ToList());
    IReadOnlyList<double?> forTwo = SharesOf(api, parts);
    api.ShareRegionEqually(DomainId, SystemLevel, null);

    // Then
    Assert.Equal(new double?[] { 0.5, 0.5, null }, forTwo);
    Assert.All(SharesOf(api, parts), share => Assert.Equal(1.0 / 3, share!.Value, 9));
    Assert.Throws<DomainRuleException>(() => api.ShareRegionEqually(UiId, SystemLevel, null));
  }

  private static IReadOnlyList<double?> SharesOf(OpenSystemApi api, IReadOnlyList<ItemId> parts)
  {
    return parts.Select(part => RegionIn(api, part).Levels.SingleOrDefault()?.Arrangement.Share).ToList();
  }

  private static RegionDto RegionIn(OpenSystemApi api, ItemId id) => api.Current.Regions.Single(region => region.Id == id);

  private static ItemId AddRing(OpenSystemApi api, ItemId? parentId)
  {
    ItemId ringId = ItemId.Parse("ring");
    api.AddRegion(ringId, "Ring", null, RegionShape.Circle, true, null, parentId, null, SystemLevel, null);
    return ringId;
  }

  private static void ConnectRegions(OpenSystemApi api, ItemId sourceId, ItemId targetId)
  {
    api.AddIntegration(new IntegrationRef(
      LinkEndRef.ForRegion(sourceId),
      IntegrationCatalog.DependentRegionId,
      LinkEndRef.ForRegion(targetId),
      IntegrationCatalog.NeededRegionId,
      IntegrationCatalog.DependsOnId));
  }

  [Fact]
  public void RegionRemovalCheckFor_ListsNestedRegionsAndConnections()
  {
    // Given
    OpenSystemApi api = ShopApiWithRegions(out _);
    ItemId ringId = AddRing(api, DomainId);
    ConnectRegions(api, UiId, ringId);

    // When
    RegionRemovalCheckDto check = api.RegionRemovalCheckFor(new[] { DomainId });
    RegionRemovalCheckDto both = api.RegionRemovalCheckFor(new[] { DomainId, ringId });

    // Then
    Assert.Equal(ringId, Assert.Single(check.NestedRegions).Id);
    Assert.Equal(ringId, Assert.Single(check.Connections).Link.Target.Id);
    Assert.Empty(both.NestedRegions);
    Assert.Equal(3, api.Current.Regions.Count);
    Assert.Throws<DomainRuleException>(() => api.RegionRemovalCheckFor(new[] { ItemId.Parse("missing") }));
  }

  [Fact]
  public async Task EditRegion_WithANewId_WritesItsFilesAndTellsTheIdChange()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    OpenSystemApi api = ShopApiWithRegions(out _, store);
    ConnectRegions(api, UiId, DomainId);
    await api.Save(null);
    List<ItemIdChange?> idChanges = new List<ItemIdChange?>();
    api.Changed += (sender, args) => idChanges.Add(args.IdChange);
    ItemId rulesId = ItemId.Parse("rules");

    // When
    api.EditRegion(DomainId, rulesId, "Rules", null, RegionShape.Circle, false, RegionColor.Parse("#AABBCC"));
    int changes = idChanges.Count;
    await api.Save(null);

    // Then
    Assert.Equal(1, changes);
    Assert.Equal(new ItemIdChange(ItemKind.Region, null, DomainId, rulesId), idChanges[0]);
    Assert.Equal(new[] { ItemRef.ForRegion(DomainId) }, store.SaveCalls.Last().FilesToDelete);
    IEnumerable<ItemRef> written = store.SaveCalls.Last().FilesToWrite.Where(file => file != ItemRef.TheSystem);
    Assert.Equal(new[] { ItemRef.ForRegion(rulesId), ItemRef.ForRegion(UiId) }, written);
  }

  [Fact]
  public void SetRegionColor_ChangesOnlyTheColor()
  {
    // Given
    OpenSystemApi api = ShopApiWithRegions(out _);
    RegionDto before = RegionIn(api, UiId);
    RegionColor blue = RegionColor.Parse("#AEC6F6");

    // When
    api.SetRegionColor(UiId, blue);

    // Then
    RegionDto after = RegionIn(api, UiId);
    Assert.Equal((before.Name, before.Shape, blue), (after.Name, after.Shape, after.Color));
    Assert.Throws<DomainRuleException>(() => api.SetRegionColor(ItemId.Parse("missing"), blue));
  }

  [Fact]
  public void Find_WithShowsRegions_FindsARegionByName()
  {
    // Given
    OpenSystemApi api = NewApi(new FakeEditLockStore(), shop: CodeMoveSystems.Shop());
    CodeScopeRef ordersLevel = CodeScopeRef.ForComponent(CodeMoveSystems.OrdersId);
    AddCircle(api, UiId, "Shown on Orders", null, ordersLevel);
    api.AddRegion(DomainId, "Shown inside", null, RegionShape.Circle, false, null, UiId, null, ordersLevel, null);
    FindRequest request = new FindRequest("shown", null, false, ShowsRegions: true);

    // When
    IReadOnlyList<FoundItemDto> found = api.Find(request);
    IReadOnlyList<FoundItemDto> onTheLevel = api.Find(request with { Scope = ordersLevel });
    IReadOnlyList<FoundItemDto> withoutRegions = api.Find(request with { ShowsRegions = false });

    // Then
    FoundItemDto nested = found.Single(item => item.Name == "Shown inside");
    Assert.Equal("«region»", nested.KindLabel);
    Assert.Equal(new[] { "Shown on Orders" }, nested.Context);
    Assert.Equal(ordersLevel, nested.Level);
    Assert.Equal(CodeBoxRef.ForOwner(CodeOwnerRef.ForRegion(DomainId)), nested.Box);
    Assert.All(found, item => Assert.Equal(FoundPlace.InsideCurrentLevel, item.Place));
    Assert.All(onTheLevel, item => Assert.Equal(FoundPlace.CurrentLevel, item.Place));
    Assert.Equal(2, onTheLevel.Count);
    Assert.DoesNotContain(withoutRegions, item => item.KindLabel == "«region»");
  }

  [Fact]
  public void Find_FromInsideARegion_FindsWhatsInItFirst()
  {
    // Given
    OpenSystemApi api = NewApi(new FakeEditLockStore(), shop: CodeMoveSystems.Shop());
    AddCircle(api, UiId, "Ui", null, SystemLevel);
    api.MoveToRegion(new[] { CodeBoxRef.ForOwner(WebRef) }, UiId, SystemLevel, NoPlaces);
    CodeScopeRef insideUi = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(CodeOwnerRef.ForRegion(UiId)));

    // When
    IReadOnlyList<FoundItemDto> found = api.Find(new FindRequest("e", insideUi, false, ShowsRegions: true));

    // Then
    FoundItemDto web = found.Single(item => item.ItemId == CodeMoveSystems.WebId);
    Assert.Equal((FoundPlace.CurrentLevel, insideUi), (web.Place, web.Level!.Value));
    Assert.Equal(FoundPlace.InsideCurrentLevel, found.Single(item => item.Name == "Page").Place);
    Assert.DoesNotContain(found, item => item.ItemId == CodeMoveSystems.OrdersId);
  }

}
