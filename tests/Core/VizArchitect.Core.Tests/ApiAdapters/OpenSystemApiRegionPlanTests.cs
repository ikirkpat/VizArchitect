using VizArchitect.CodePort;
using VizArchitect.Core.Api;
using VizArchitect.Core.ApiAdapters;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Core.Tests.Planning;
using VizArchitect.Domain.Common;
using PlanItemRef = VizArchitect.Core.Api.PlanItemRef;

namespace VizArchitect.Core.Tests.ApiAdapters;

public class OpenSystemApiRegionPlanTests
{
  private static readonly CodeScopeRef SystemLevel = CodeScopeRef.ForSystem();
  private static readonly RegionPlaceDto[] NoPlaces = Array.Empty<RegionPlaceDto>();
  private static readonly CodeBoxRef Orders = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(ItemId.Parse("orders")));
  private static readonly CodeBoxRef Billing = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(ItemId.Parse("billing")));
  private static readonly ItemId NewId = ItemId.Parse("new");

  public static TheoryData<string> Writes => new TheoryData<string>(WritesByName.Keys);

  private static readonly Dictionary<string, Action<OpenSystemApi>> WritesByName = new Dictionary<string, Action<OpenSystemApi>>
  {
    ["add"] = api => api.AddRegion(NewId, "New", null, RegionShape.Hexagon, true, null, RegionPlans.UiId, null, SystemLevel, new RegionArrangementDto(X: 5, Y: 6)),
    ["edit"] = api => api.EditRegion(RegionPlans.UiId, NewId, "Front end", "Screens", RegionShape.Triangle, false, RegionPlans.Green),
    ["color"] = api => api.SetRegionColor(RegionPlans.UiId, RegionColor.Parse("#102030")),
    ["remove"] = api => api.RemoveRegion(RegionPlans.DomainId),
    ["place"] = api => api.MoveToRegion(new[] { Billing }, RegionPlans.UiId, SystemLevel, NoPlaces),
    ["nest"] = api => api.MoveToRegion(new[] { CodeBoxRef.ForOwner(CodeOwnerRef.ForRegion(RegionPlans.UiId)) }, RegionPlans.DomainId, SystemLevel, NoPlaces),
    ["arrange"] = api => api.ArrangeRegions(SystemLevel, new[] { new RegionPlaceDto(RegionPlans.UiId, new RegionArrangementDto(X: 1.5, Y: -2, Rotation: 30)) }),
    ["surround"] = api => api.SurroundRegion(RegionPlans.UiId, RegionPlans.RingId, SystemLevel, NoPlaces),
    ["divide"] = api => api.AddSubRegion(NewId, "New", null, null, RegionPlans.UiId, SystemLevel),
    ["reorder"] = api => api.MoveSubRegion(RegionPlans.SecondId, null, SystemLevel),
    ["share"] = api => api.ShareRegionEqually(RegionPlans.DomainId, SystemLevel, null),
    ["remove several"] = api => api.RemoveItems(new[] { PlanItemRef.ForRegion(RegionPlans.UiId), PlanItemRef.ForRegion(RegionPlans.RingId) }),
  };

  [Theory]
  [MemberData(nameof(Writes))]
  public void EveryRegionWrite_UnderAPlan_ChangesThePlanAndNotTheActualState(string write)
  {
    // Given
    SoftwareSystem system = RegionPlans.Shop();
    List<Region> before = system.Regions.ToList();
    OpenSystemApi api = PlannedApi(system);
    List<ChangeSummaryDto?> summaries = new List<ChangeSummaryDto?>();
    api.Changed += (sender, args) => summaries.Add(args.Summary);

    // When
    WritesByName[write](api);

    // Then
    Assert.Equal(before, system.Regions);
    Assert.NotEmpty(Assert.Single(system.Plans).Entries);
    Assert.NotNull(Assert.Single(summaries));
  }

  [Theory]
  [InlineData("add")]
  [InlineData("edit")]
  [InlineData("color")]
  [InlineData("place")]
  [InlineData("nest")]
  [InlineData("arrange")]
  [InlineData("surround")]
  [InlineData("divide")]
  [InlineData("reorder")]
  [InlineData("share")]
  public void ARegionWrite_UnderAPlan_ShowsWhatItWouldDoWithoutOne(string write)
  {
    // Given
    OpenSystemApi actual = NewApi(RegionPlans.Shop());
    OpenSystemApi planned = PlannedApi(RegionPlans.Shop());

    // When
    WritesByName[write](actual);
    WritesByName[write](planned);

    // Then
    List<RegionDto> expected = actual.Current.Regions.ToList();
    List<RegionDto> shown = planned.Current.Regions.ToList();
    Assert.Equal(expected.Select(region => region.Id), shown.Select(region => region.Id));
    foreach ((RegionDto wanted, RegionDto got) in expected.Zip(shown))
    {
      Assert.Equal((wanted.Name, wanted.Shape, wanted.IsHollow, wanted.ParentId, wanted.SurroundedById), (got.Name, got.Shape, got.IsHollow, got.ParentId, got.SurroundedById));
      Assert.Equal(wanted.Levels, got.Levels);
      Assert.Equal(wanted.Placements.Select(placement => placement.Node), got.Placements.Select(placement => placement.Node));
    }
  }

  [Fact]
  public void RemoveRegion_ThePlanAdded_LeavesNothingOfItInThePlan()
  {
    // Given
    SoftwareSystem system = RegionPlans.Shop();
    OpenSystemApi api = PlannedApi(system);
    WritesByName["add"](api);
    api.MoveToRegion(new[] { Billing }, NewId, SystemLevel, NoPlaces);
    api.MoveToRegion(new[] { Billing }, null, SystemLevel, NoPlaces);
    api.MoveToRegion(new[] { Billing }, NewId, SystemLevel, NoPlaces);

    // When
    api.RemoveRegion(NewId);

    // Then
    Assert.DoesNotContain(api.Current.Regions, region => region.Id == NewId);
    Assert.Equal(new[] { Billing }, api.Current.Regions.Single(region => region.Id == RegionPlans.UiId).Placements.Select(placement => placement.Node));
    Assert.All(system.Plans[0].Entries, entry => Assert.NotEqual(Core.Planning.PlanItemRef.ForRegion(NewId), entry.Item));
  }

  [Fact]
  public void MoveToRegion_OneThePlanRemoves_IsRefused()
  {
    // Given
    OpenSystemApi api = PlannedApi(RegionPlans.Shop());
    api.RemoveRegion(RegionPlans.UiId);

    // When / Then
    DomainRuleException refusal = Assert.Throws<DomainRuleException>(() => api.MoveToRegion(new[] { Billing }, RegionPlans.UiId, SystemLevel, NoPlaces));
    Assert.Equal(PlanEditor.RemovedItemReason, refusal.Message);
  }

  [Fact]
  public void PlanChanges_ARegionAndANodeInIt_SayWhichLevelToGoTo()
  {
    // Given
    OpenSystemApi api = PlannedApi(RegionPlans.Shop());
    CodeScopeRef ordersLevel = CodeScopeRef.ForComponent(ItemId.Parse("orders"));
    CodeBoxRef apiUnit = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api")));

    // When
    api.AddRegion(NewId, "New", null, RegionShape.Circle, false, null, null, null, SystemLevel, null);
    api.MoveToRegion(new[] { Orders }, null, SystemLevel, NoPlaces);
    api.MoveToRegion(new[] { apiUnit }, NewId, SystemLevel, NoPlaces);

    // Then
    PlanChangeDto added = Assert.Single(api.PlanChanges).Children.Single(change => change.Item == PlanItemRef.ForRegion(NewId));
    CodeBoxRef newBox = CodeBoxRef.ForOwner(CodeOwnerRef.ForRegion(NewId));
    Assert.Equal((ordersLevel, newBox), (added.Level, added.Box));
    PlanChangeDto placed = Assert.Single(added.Children);
    Assert.Equal(PlanItemRef.ForRegionPlacement(apiUnit), placed.Item);
    Assert.Equal((ordersLevel, newBox), (placed.Level, placed.Box));
  }

  [Fact]
  public void RevertPlanItem_OneNodesPlace_LeavesTheRegionsOtherChanges()
  {
    // Given
    OpenSystemApi api = PlannedApi(RegionPlans.Shop());
    WritesByName["color"](api);
    api.MoveToRegion(new[] { Orders }, RegionPlans.UiId, SystemLevel, NoPlaces);

    // When
    api.RevertPlanItem(PlanItemRef.ForRegionPlacement(Orders));

    // Then
    Assert.Equal(new[] { Orders }, api.Current.Regions.Single(region => region.Id == RegionPlans.DomainId).Placements.Select(placement => placement.Node));
    Assert.Equal(RegionColor.Parse("#102030"), api.Current.Regions.Single(region => region.Id == RegionPlans.UiId).Color);
  }

  [Theory]
  [InlineData("ui")]
  [InlineData("ring")]
  public void RevertPlanItem_EitherRegionOfAMiddle_PutsBothBack(string reverted)
  {
    // Given
    SoftwareSystem system = RegionPlans.Shop();
    system.ArrangeRegions(new[] { new RegionPlace(RegionPlans.UiId, new RegionArrangement(MapLevelKey.ForSystem()) { Center = new RegionSpot(7, 8), Size = new RegionSize(90, 90) }) });
    OpenSystemApi api = PlannedApi(system);
    WritesByName["surround"](api);

    // When
    api.RevertPlanItem(PlanItemRef.ForRegion(ItemId.Parse(reverted)));

    // Then
    RegionDto ui = api.Current.Regions.Single(region => region.Id == RegionPlans.UiId);
    Assert.Null(ui.SurroundedById);
    Assert.Equal(new RegionArrangementDto(X: 7, Y: 8, Width: 90, Height: 90), Assert.Single(ui.Levels).Arrangement);
    Assert.Empty(api.PlanChanges);
  }

  [Fact]
  public void EditRegion_ANewIdForASavedAndAnAddedRegion_KeepsWhatTheyHold()
  {
    // Given
    SoftwareSystem system = RegionPlans.Shop();
    OpenSystemApi api = PlannedApi(system);
    api.AddRegion(NewId, "New", null, RegionShape.Circle, true, null, null, null, SystemLevel, null);
    api.SurroundRegion(RegionPlans.UiId, NewId, SystemLevel, NoPlaces);
    api.SetRegionColor(RegionPlans.FirstId, RegionColor.Parse("#102030"));
    ItemId layersId = ItemId.Parse("layers");
    ItemId ringedId = ItemId.Parse("ringed");

    // When
    api.EditRegion(RegionPlans.DomainId, layersId, "Layers", null, RegionShape.Circle, false, RegionPlans.Green);
    api.EditRegion(NewId, ringedId, "Ringed", null, RegionShape.Circle, true, RegionPlans.Green);
    api.MoveSubRegion(RegionPlans.SecondId, null, SystemLevel);

    // Then
    Assert.Equal(layersId, api.Current.Regions.Single(region => region.Id == RegionPlans.FirstId).ParentId);
    Assert.Equal(ringedId, api.Current.Regions.Single(region => region.Id == RegionPlans.UiId).SurroundedById);
    Assert.All(Flattened(api.PlanChanges), change => Assert.Null(change.Status.Problem));
    Core.Planning.Entries.PlanEntry first = system.Plans[0].Entries.Single(entry => entry.Item == Core.Planning.PlanItemRef.ForRegion(RegionPlans.FirstId));
    Assert.Equal(new[] { PlanFields.Color }, first.Fields.Keys);
  }

  [Fact]
  public void MoveToRegion_ThatNestsAConnectedRegion_RemovesTheConnectionInThePlan()
  {
    // Given
    SoftwareSystem system = RegionPlans.Shop();
    Integration connection = new Integration(
      LinkEnd.ForRegion(RegionPlans.UiId),
      IntegrationCatalog.DependentRegionId,
      LinkEnd.ForRegion(RegionPlans.DomainId),
      IntegrationCatalog.NeededRegionId,
      IntegrationCatalog.DependsOnId);
    system.AddIntegration(connection);
    OpenSystemApi api = PlannedApi(system);

    // When
    WritesByName["nest"](api);

    // Then
    PlanChangeDto removed = Assert.Single(Flattened(api.PlanChanges), change => change.Item.Link is not null);
    Assert.Equal(new[] { PlanStatus.Removed }, removed.Status.Statuses);
    Assert.Equal(new[] { connection }, system.Integrations);
  }

  [Fact]
  public void Current_UnderAPlan_GivesEachRegionsStatus()
  {
    // Given
    SoftwareSystem system = RegionPlans.Shop();
    OpenSystemApi api = PlannedApi(system);

    // When
    api.SetRegionColor(RegionPlans.UiId, RegionColor.Parse("#102030"));

    // Then
    Assert.Equal(new[] { PlanStatus.Modified }, api.Current.Regions.Single(region => region.Id == RegionPlans.UiId).PlanStatus!.Value.Statuses);
    Assert.Equal(new[] { PlanStatus.Unchanged }, api.Current.Regions.Single(region => region.Id == RegionPlans.RingId).PlanStatus!.Value.Statuses);
  }

  [Fact]
  public void ResetRegions_UnderAPlan_GoesIntoThePlan()
  {
    // Given
    SoftwareSystem system = RegionPlans.Shop();
    RegionArrangement saved = new RegionArrangement(MapLevelKey.ForSystem()) { Center = new RegionSpot(5, 6), Rotation = 30 };
    system.ArrangeRegions(new[] { new RegionPlace(RegionPlans.UiId, saved) });
    OpenSystemApi api = PlannedApi(system);

    // When
    api.ResetRegions(SystemLevel, null);

    // Then
    Assert.Empty(api.Current.Regions.Single(region => region.Id == RegionPlans.UiId).Levels);
    Assert.Equal(new[] { saved }, system.RegionWithId(RegionPlans.UiId).Arrangements);
    Assert.Equal(Core.Planning.PlanItemRef.ForRegion(RegionPlans.UiId), Assert.Single(system.Plans[0].Entries).Item);
  }

  [Theory]
  [InlineData(true)]
  [InlineData(false)]
  public void ResetRegions_WithNothingArrangedOnTheLevel_ChangesNothing(bool isPlanOpen)
  {
    // Given
    OpenSystemApi api = isPlanOpen ? PlannedApi(RegionPlans.Shop()) : NewApi(RegionPlans.Shop());
    int changes = 0;
    api.Changed += (sender, args) => changes++;

    // When
    api.ResetRegions(SystemLevel, null);

    // Then
    Assert.Equal(0, changes);
  }

  [Fact]
  public void EditComponent_UnderAPlan_KeepsItInItsRegionWithNoRegionChange()
  {
    // Given
    SoftwareSystem system = RegionPlans.Shop();
    OpenSystemApi api = PlannedApi(system);
    ItemId ordersId = ItemId.Parse("orders");
    ItemId salesId = ItemId.Parse("sales");

    // When
    api.EditComponent(ordersId, salesId, "Sales", null);
    IReadOnlyList<Core.Planning.Entries.PlanEntry> afterTheRename = system.Plans[0].Entries;
    PlacementDto placedAfterTheRename = Assert.Single(api.Current.Regions.Single(region => region.Id == RegionPlans.DomainId).Placements);
    api.MoveToRegion(new[] { CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(salesId)) }, RegionPlans.UiId, SystemLevel, Array.Empty<RegionPlaceDto>());

    // Then
    Assert.Equal(Core.Planning.PlanItemRef.ForComponent(ordersId), Assert.Single(afterTheRename).Item);
    Assert.Equal(CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(salesId)), placedAfterTheRename.Node);
    Assert.Equal(Core.Planning.PlanItemRef.ForRegionPlacement(RegionPlans.Orders), system.Plans[0].Entries.Single(entry => entry.Item.Kind == ItemKind.RegionPlacement).Item);
    RegionDto ui = api.Current.Regions.Single(region => region.Id == RegionPlans.UiId);
    Assert.Equal(CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(salesId)), Assert.Single(ui.Placements).Node);
    Assert.Equal(new[] { RegionPlans.Orders }, system.RegionWithId(RegionPlans.DomainId).Nodes);
  }

  private static IEnumerable<PlanChangeDto> Flattened(IEnumerable<PlanChangeDto> changes)
  {
    return changes.SelectMany(change => Flattened(change.Children).Prepend(change));
  }

  private static OpenSystemApi PlannedApi(SoftwareSystem system)
  {
    OpenSystemApi api = NewApi(system);
    api.StartPlan(ItemId.Parse("move-things"), "Move things", null, Array.Empty<string>());
    return api;
  }

  private static OpenSystemApi NewApi(SoftwareSystem system)
  {
    OpenSystemPorts ports = CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings(), new FakeEditLockStore(), FakeClock.AtTen());
    OpenSystem openSystem = new OpenSystem(system, "/systems/shop", ports, Editor.Desktop());
    return new OpenSystemApi(openSystem, Array.Empty<ICodeAdapter>(), new FakeDiskProbe());
  }
}
