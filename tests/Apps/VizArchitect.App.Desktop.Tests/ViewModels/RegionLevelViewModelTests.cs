using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class RegionLevelViewModelTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId PaymentsId = ItemId.Parse("payments");
  private static readonly ItemId DomainId = ItemId.Parse("domain");
  private static readonly ItemId CoreId = ItemId.Parse("core");
  private static readonly CodeOwnerRef Orders = CodeOwnerRef.ForComponent(OrdersId);
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("api"));
  private static readonly CodeOwnerRef Payments = CodeOwnerRef.ForExternalSystem(PaymentsId);

  [Fact]
  public void Boxes_AreTheRegionsContentsWithEachKindsOwnMenu()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithNestedRegions();
    CodeBoxDto order = RegionBoxes.Box(Api, "Order") with { Ref = CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Shop.Order")), Kind = CodeNodeKind.Type, CanExpand = true };
    openSystem.AnswerCodeMap(request => RegionBoxes.Map(
      RegionBoxes.Box(Orders, "Orders"),
      RegionBoxes.Box(Api, "Orders API") with { CanExpand = true },
      RegionBoxes.Box(Payments, "Payments") with { Ownership = CodeOwnership.External },
      order,
      RegionBoxes.Circle("core")));
    SystemMapViewModel map = NewMap(openSystem);

    // When
    map.Show(MapPlace.ForRegion(DomainId));

    // Then
    RegionLevelViewModel level = Assert.IsType<RegionLevelViewModel>(map.Level);
    Assert.Equal(new[] { "Orders", "Orders API", "Payments", "Order", "core" }, level.Boxes.Select(box => box.Name));
    Assert.Equal(MapPlace.ForRegion(DomainId).Scope, openSystem.CodeMapRequests[^1].Scope);
    string[] open = { MapText.Open, MapText.OpenInNewTab, MapText.SplitToNewWindow };
    string[] connections = { MapText.ShowConnectionsTo, MapText.ShowConnectionsFrom };
    Assert.Equal(open.Append(MapText.EditComponent).Append(MapText.RenameComponent).Append(MapText.Hide).Concat(connections).Append(MapText.RemoveComponent), MenuOf(level, 0));
    Assert.Equal(open.Concat(new[] { MapText.EditBuildUnit, MapText.RenameBuildUnit, MapText.EditCode, MapText.GenerateCode, MapText.Expand, MapText.Hide, MapText.HideEverythingElse }).Concat(connections).Append(MapText.MoveToComponent).Append(MapText.RemoveBuildUnit), MenuOf(level, 1));
    Assert.Equal(new[] { MapText.EditExternalSystem, MapText.RenameExternalSystem, MapText.Hide }.Concat(connections).Append(MapText.RemoveExternalSystem), MenuOf(level, 2));
    Assert.Equal(open.Concat(new[] { MapText.Expand, MapText.Cut, MapText.Paste, MapText.Hide, MapText.HideEverythingElse }).Concat(connections), MenuOf(level, 3));
    Assert.Equal(open.Append(MapText.Collapse).Append(MapText.AddRegion), MenuOf(level, 4).Take(5));
  }

  [Fact]
  public async Task RemoveSelected_RemovesTheComponentAfterAsking()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithNestedRegions();
    openSystem.AnswerCodeMap(request => RegionBoxes.Map(RegionBoxes.Box(Orders, "Orders")));
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(true);
    SystemMapViewModel map = new SystemMapViewModel(openSystem, dialogs, NoCodeEditor.Open, new InlineBackgroundRunner());
    map.Show(MapPlace.ForRegion(DomainId));
    map.Level.Selection.Replace(map.Level.Boxes[0]);

    // When
    await map.Level.RemoveSelectedCommand.ExecuteAsync(null);

    // Then
    Assert.Empty(openSystem.Current.Components);
  }

  [Fact]
  public void OpenBox_AComponent_ShowsItsLevel()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithNestedRegions();
    openSystem.AnswerCodeMap(request => RegionBoxes.Map(RegionBoxes.Box(Orders, "Orders")));
    SystemMapViewModel map = NewMap(openSystem);
    map.Show(MapPlace.ForRegion(DomainId));

    // When
    map.Level.OpenBoxCommand.Execute(new BoxOpenRequest(map.Level.Boxes[0], OpenWay.InPlace));

    // Then
    Assert.Equal(OrdersId, Assert.IsType<ComponentLevelViewModel>(map.Level).ComponentId);
  }

  [Fact]
  public void Breadcrumbs_AreWorldSystemEachRegionAroundItThenItself()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithNestedRegions();
    openSystem.AnswerCodeMap(PathsToRegions);
    SystemMapViewModel map = NewMap(openSystem);

    // When
    map.Show(MapPlace.ForRegion(CoreId));
    List<string> texts = map.Breadcrumbs.Select(crumb => crumb.Text).ToList();
    map.Breadcrumbs[2].Command.Execute(null);

    // Then
    Assert.Equal(new[] { MapText.World, "Shop", "Domain", "Core" }, texts);
    Assert.Equal(MapPlace.ForRegion(DomainId), map.PlaceOf(map.Level));
    Assert.Equal("Domain", map.Tabs.Active.Name);
  }

  [Fact]
  public async Task DropInRegion_OnEmptySpace_PutsItInTheOpenedRegion()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithNestedRegions();
    openSystem.MoveToRegion(new[] { CodeBoxRef.ForOwner(Orders) }, CoreId, CodeScopeRef.ForSystem(), Array.Empty<RegionPlaceDto>());
    openSystem.AnswerCodeMap(request => RegionBoxes.Map(RegionBoxes.Circle("core", RegionBoxes.Box(Orders, "Orders"))));
    SystemMapViewModel map = NewMap(openSystem);
    map.Show(MapPlace.ForRegion(DomainId));

    // When
    bool isMoved = await map.Level.DropInRegion(new[] { map.Level.Boxes[0].Children[0].Key }, null);

    // Then
    Assert.True(isMoved);
    RegionDto domain = openSystem.Current.Regions.Single(region => region.Id == DomainId);
    Assert.Equal(CodeBoxRef.ForOwner(Orders), Assert.Single(domain.Placements).Node);
  }

  [Fact]
  public async Task AddRegion_OnEmptySpace_NestsItInTheOpenedRegion()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithNestedRegions();
    CodeScopeRef domain = MapPlace.ForRegion(DomainId).Scope!.Value;
    RegionDialogViewModel dialog = RegionDialogViewModel.ForAdd(openSystem, domain, new MapDropSpot(10, 20));
    dialog.IdText = "ports";
    dialog.Name = "Ports";

    // When
    bool isAdded = await dialog.Confirm();

    // Then
    Assert.True(isAdded);
    Assert.Equal(DomainId, openSystem.Current.Regions[^1].ParentId);
  }

  private static CodeMapDto PathsToRegions(CodeMapRequest request)
  {
    CodeCrumbDto domain = new CodeCrumbDto("Domain", MapPlace.ForRegion(DomainId).Scope!.Value);
    CodeCrumbDto core = new CodeCrumbDto("Core", MapPlace.ForRegion(CoreId).Scope!.Value);
    CodeCrumbDto[] path = request.Scope == core.Scope ? new[] { domain, core } : new[] { domain };
    return RegionBoxes.Map() with { Path = path };
  }

  // The box's menu, without the region and comment items every level adds.
  private static IEnumerable<string> MenuOf(MapLevelViewModel level, int index)
  {
    level.Selection.Replace(level.Boxes[index]);
    return level.BoxMenuItems.Select(item => item.Header).Where(header => header != MapText.MoveToRegion);
  }

  private static SystemMapViewModel NewMap(FakeOpenSystem openSystem)
  {
    return new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
  }

  private static FakeOpenSystem SystemWithNestedRegions()
  {
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    openSystem.AddExternalSystem(PaymentsId, "Payments", null);
    openSystem.AddRegion(DomainId, "Domain", null, RegionShape.Circle, false, null, null, null, CodeScopeRef.ForSystem(), null);
    openSystem.AddRegion(CoreId, "Core", null, RegionShape.Circle, false, null, DomainId, null, CodeScopeRef.ForSystem(), null);
    return openSystem;
  }
}
