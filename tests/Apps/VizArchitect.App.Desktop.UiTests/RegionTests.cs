using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class RegionTests
{
  [AvaloniaFact]
  public void AddRegionFromTheMapMenu_AsksForItsDetailsAndAddsIt()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out _);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    Point emptySpace = new Point(30, canvas.Bounds.Height - 30);
    Point mapSpot = canvas.Viewport.ToMapPoint(emptySpace);
    dialogs.AnswerDialog(dialogViewModel =>
    {
      RegionDialogViewModel dialog = (RegionDialogViewModel)dialogViewModel;
      dialog.IdText = "domain";
      dialog.Name = "Domain";
      return dialog.Confirm();
    });

    // When
    RightClickAt(window, canvas, emptySpace);
    MenuItem addRegion = canvas.MapMenu!.GetRealizedContainers().OfType<MenuItem>().Single(item => Equals(item.Header, MapText.AddRegion));
    addRegion.Command!.Execute(addRegion.CommandParameter);
    Dispatcher.UIThread.RunJobs();

    // Then
    RegionDto region = Assert.Single(viewModel.Map!.Level.OpenSystem.Current.Regions);
    Assert.Equal("Domain", region.Name);
    RegionPlacementOnLevelDto level = Assert.Single(region.Levels);
    Assert.Equal(CodeScopeRef.ForSystem(), level.Level);
    Assert.Equal(new RegionArrangementDto(X: mapSpot.X, Y: mapSpot.Y), level.Arrangement);
  }

  [AvaloniaFact]
  public void TheRegionDialog_KeepsThePickedColorAndTakesOneFromTheRing()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    RegionDialogViewModel viewModel = RegionDialogViewModel.ForAdd(openSystem, CodeScopeRef.ForSystem(), null);
    RegionDialog dialog = new RegionDialog(viewModel);
    dialog.Show();
    Dispatcher.UIThread.RunJobs();
    RegionColorField field = dialog.FindControl<RegionColorField>("ColorField")!;
    ColorSpectrum ring = field.FindControl<ColorSpectrum>("Ring")!;
    ColorSlider brightness = field.FindControl<ColorSlider>("Brightness")!;
    RegionColor colorWhenShown = viewModel.Color.Color;

    // When
    viewModel.Color.PickCommand.Execute(openSystem.RegionPastels[0]);
    Dispatcher.UIThread.RunJobs();
    Avalonia.Media.Color ringAfterThePick = ring.Color;
    brightness.HsvColor = new Avalonia.Media.HsvColor(1, 0, 1, 0);
    brightness.HsvColor = new Avalonia.Media.HsvColor(1, 0, 1, 1);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(openSystem.SuggestedRegionColor, colorWhenShown);
    Assert.Equal(Avalonia.Media.Color.Parse(openSystem.RegionPastels[0].Value), ringAfterThePick);
    Assert.Equal(RegionColor.Parse("#FF0000"), viewModel.Color.Color);
  }

  [AvaloniaFact]
  public void ARegion_IsDrawnDashedWithItsNodesInside()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out _, out _);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    CodeBoxDto orders = RegionBoxes.Box(CodeOwnerRef.ForComponent(MapWindowDriver.OrdersId), "Orders");

    // When
    ShowRegions(viewModel, RegionBoxes.Circle("domain", orders));

    // Then
    string domain = RegionBoxes.KeyOf("domain");
    Assert.NotNull(canvas.BorderDashesOf(domain));
    Assert.Equal(RegionTones.FillOf(RegionBoxes.Color), ColorOf(canvas.ContentFillOf(domain)));
    Assert.True(canvas.LaidOutBoxes[domain].Contains(canvas.LaidOutBoxes["orders"]));
    Assert.False(canvas.LaidOutBoxes[domain].Intersects(canvas.LaidOutBoxes["billing"]));
    Assert.True(canvas.LaidOutBoxes[domain].Contains(canvas.RegionNameSpotOf(domain)!.Value));
    Assert.True(canvas.RegionNameSpotOf(domain)!.Value.Contains(canvas.ToggleSpotOf(domain)!.Value));
  }

  [AvaloniaFact]
  public void AnOnionAndADividedRing_ClickFindsTheRightRegion()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out _, out _);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    RegionLookDto ringLook = new RegionLookDto(RegionShape.Circle, true, RegionBoxes.Color, new RegionArrangementDto(), null, ItemId.Parse("core"));
    RegionLookDto firstLook = new RegionLookDto(null, false, RegionBoxes.Color, new RegionArrangementDto(), 1, null);
    RegionLookDto secondLook = firstLook with { SubRegionOrder = 2 };
    CodeBoxDto ring = RegionBoxes.WithLook("ring", ringLook, RegionBoxes.WithLook("first", firstLook), RegionBoxes.WithLook("second", secondLook));
    ShowRegions(viewModel, ring, RegionBoxes.Circle("core"));
    canvas.Level!.RequestFitToView();
    Dispatcher.UIThread.RunJobs();

    foreach (string id in new[] { "core", "first", "second" })
    {
      // When
      string key = RegionBoxes.KeyOf(id);
      Point name = canvas.Viewport.ToScreenPoint(canvas.RegionNameSpotOf(key)!.Value.Center);
      LeftClickAt(window, canvas, name);

      // Then
      Assert.Equal(key, canvas.Level!.Selection.SingleBox?.Key);
    }
  }

  [AvaloniaFact]
  public void AddRegionFromInsideARegion_NestsItAtTheSpotMeasuredFromThatRegion()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out _);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    RegionArrangementDto quarterTurned = new RegionArrangementDto(X: 300, Y: 250, Rotation: 90, Width: 400, Height: 400);
    RegionLookDto look = new RegionLookDto(RegionShape.Circle, false, RegionBoxes.Color, quarterTurned, null, null);
    ShowRegions(viewModel, RegionBoxes.WithLook("domain", look));
    dialogs.AnswerDialog(dialogViewModel =>
    {
      RegionDialogViewModel dialog = (RegionDialogViewModel)dialogViewModel;
      dialog.IdText = "core";
      dialog.Name = "Core";
      return dialog.Confirm();
    });

    // When
    RightClickAt(window, canvas, canvas.Viewport.ToScreenPoint(new Point(300, 330)));
    MenuItem addRegion = canvas.BoxMenu!.GetRealizedContainers().OfType<MenuItem>().Single(item => Equals(item.Header, MapText.AddRegion));
    addRegion.Command!.Execute(addRegion.CommandParameter);
    Dispatcher.UIThread.RunJobs();

    // Then
    RegionDto region = Assert.Single(viewModel.Map!.Level.OpenSystem.Current.Regions);
    Assert.Equal(ItemId.Parse("domain"), region.ParentId);
    RegionArrangementDto arrangement = Assert.Single(region.Levels).Arrangement;
    Assert.Equal(80, arrangement.X!.Value, 3);
    Assert.Equal(0, arrangement.Y!.Value, 3);
  }

  [AvaloniaFact]
  public void DraggingANodeOntoARegion_HighlightsItAndPlacesTheNode()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out _, out _);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    FakeOpenSystem openSystem = AddDomainRegion(viewModel);
    ShowRegions(viewModel, RegionBoxes.Circle("domain"));
    string domain = RegionBoxes.KeyOf("domain");
    Point orders = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes["orders"].Center);
    Point region = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[domain].Center);

    // When
    DragWithoutReleasing(window, canvas, orders, region);
    BoxLook whileOver = canvas.LookOf(domain);
    ReleaseAt(window, canvas, region);

    // Then
    Assert.Equal(BoxLook.DropTarget, whileOver);
    Assert.Equal(BoxLook.Normal, canvas.LookOf(domain));
    Assert.Equal(OrdersNode, Assert.Single(openSystem.Current.Regions.Single().Placements).Node);
  }

  [AvaloniaFact]
  public void DraggingANodeOntoARegionThatRefusesIt_ShowsNotAllowedAndPutsItBack()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out _);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    FakeOpenSystem openSystem = AddDomainRegion(viewModel);
    openSystem.RefusedRegions[ItemId.Parse("domain")] = "Not there.";
    openSystem.MoveToRegionCheck = openSystem.MoveToRegionCheck with { RefusedReason = "Not there." };
    ShowRegions(viewModel, RegionBoxes.Circle("domain"));
    string domain = RegionBoxes.KeyOf("domain");
    Rect before = canvas.LaidOutBoxes["orders"];
    Point region = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[domain].Center);

    // When
    DragWithoutReleasing(window, canvas, canvas.Viewport.ToScreenPoint(before.Center), region);
    BoxLook whileOver = canvas.LookOf(domain);
    ReleaseAt(window, canvas, region);

    // Then
    Assert.Equal(BoxLook.NotAllowed, whileOver);
    Assert.Equal(new[] { "Not there." }, dialogs.ErrorsShown);
    Assert.Equal(before.X, canvas.LaidOutBoxes["orders"].X, 3);
    Assert.Equal(before.Y, canvas.LaidOutBoxes["orders"].Y, 3);
  }

  [AvaloniaFact]
  public void DraggingANodeOutOfItsRegion_TakesItOut()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out _, out _);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    FakeOpenSystem openSystem = AddDomainRegion(viewModel);
    openSystem.MoveToRegion(new[] { OrdersNode }, ItemId.Parse("domain"), CodeScopeRef.ForSystem(), Array.Empty<RegionPlaceDto>());
    ShowRegions(viewModel, RegionBoxes.Circle("domain", RegionBoxes.Box(CodeOwnerRef.ForComponent(MapWindowDriver.OrdersId), "Orders")));
    Point orders = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes["orders"].Center);
    Point outside = new Point(30, canvas.Bounds.Height - 30);

    // When
    DragWithoutReleasing(window, canvas, orders, outside);
    Point draggedTo = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes["orders"].Center);
    ReleaseAt(window, canvas, outside);

    // Then
    Assert.Equal(outside.X, draggedTo.X, 1);
    Assert.Empty(openSystem.Current.Regions.Single().Placements);
  }

  [AvaloniaFact]
  public void MoveToRegionFromTheMenu_PlacesTheSelection()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out _);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    FakeOpenSystem openSystem = AddDomainRegion(viewModel);
    ShowRegions(viewModel, RegionBoxes.Circle("domain"));
    dialogs.AnswerDialog(dialogViewModel => ((MoveToRegionDialogViewModel)dialogViewModel).Confirm());

    // When
    RightClickAt(window, canvas, canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes["orders"].Center));
    MenuItem move = canvas.BoxMenu!.GetRealizedContainers().OfType<MenuItem>().Single(item => Equals(item.Header, MapText.MoveToRegion));
    move.Command!.Execute(move.CommandParameter);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(OrdersNode, Assert.Single(openSystem.Current.Regions.Single().Placements).Node);
  }

  [AvaloniaFact]
  public void DroppingABuildUnitOnAnotherComponent_StillMovesItThere()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out _, out _);
    FakeOpenSystem openSystem = AddDomainRegion(viewModel);
    openSystem.AddBuildUnit(MapWindowDriver.OrdersId, ItemId.Parse("api"), "Api", null, null, null);
    CodeBoxDto api = RegionBoxes.Box(CodeOwnerRef.ForBuildUnit(MapWindowDriver.OrdersId, ItemId.Parse("api")), "Api");
    CodeBoxDto billing = RegionBoxes.Box(CodeOwnerRef.ForComponent(MapWindowDriver.BillingId), "Billing");
    openSystem.ScriptCodeMap(CodeScopeRef.ForComponent(MapWindowDriver.OrdersId), RegionBoxes.Map(api, RegionBoxes.Circle("domain", billing)));
    MapWindowDriver.DoubleClickBox(window, MapWindowDriver.CanvasOf(window), "orders", RawInputModifiers.None);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    string billingKey = MapBoxViewModel.KeyOf(CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(MapWindowDriver.BillingId)));
    Point target = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[billingKey].Center);

    // When
    DragWithoutReleasing(window, canvas, canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes["api"].Center), target);
    ReleaseAt(window, canvas, target);

    // Then
    Assert.Single(openSystem.Current.Components.Single(component => component.Id == MapWindowDriver.BillingId).BuildUnits);
    Assert.Empty(openSystem.Current.Regions.Single().Placements);
  }

  [AvaloniaFact]
  public void DraggingARegion_MovesItsContentsAndWritesOnceOnRelease()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out _, out _);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    FakeOpenSystem openSystem = AddDomainRegion(viewModel);
    ShowRegions(viewModel, RegionBoxes.Circle("domain", RegionBoxes.Box(CodeOwnerRef.ForComponent(MapWindowDriver.OrdersId), "Orders")));
    string domain = RegionBoxes.KeyOf("domain");
    Point centerBefore = canvas.LaidOutBoxes[domain].Center;
    Point ordersBefore = canvas.LaidOutBoxes["orders"].Center;
    Point grabbed = canvas.Viewport.ToScreenPoint(canvas.RegionNameSpotOf(domain)!.Value.Center);
    Vector moved = new Vector(60, 40);

    // When
    DragWithoutReleasing(window, canvas, grabbed, grabbed + (moved * canvas.Viewport.Zoom));
    int writesWhileDragged = openSystem.Arrangements.Count;
    Point ordersWhileDragged = canvas.LaidOutBoxes["orders"].Center;
    ReleaseAt(window, canvas, grabbed + (moved * canvas.Viewport.Zoom));

    // Then
    Assert.Equal(0, writesWhileDragged);
    Assert.Equal(ordersBefore.X + moved.X, ordersWhileDragged.X, 3);
    Assert.Equal(ordersBefore.Y + moved.Y, ordersWhileDragged.Y, 3);
    RegionPlaceDto place = Assert.Single(Assert.Single(openSystem.Arrangements));
    Assert.Equal(centerBefore.X + moved.X, place.Arrangement.X!.Value, 3);
    Assert.Equal(centerBefore.Y + moved.Y, place.Arrangement.Y!.Value, 3);
  }

  [AvaloniaFact]
  public void DraggingTheAnchor_TurnsTheRegionAndKeepsTextUpright()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out _, out _);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    FakeOpenSystem openSystem = AddDomainRegion(viewModel);
    RegionArrangementDto placed = new RegionArrangementDto(X: 300, Y: 260, Width: 360, Height: 240);
    RegionLookDto look = new RegionLookDto(RegionShape.Rectangle, false, RegionBoxes.Color, placed, null, null);
    ShowRegions(viewModel, RegionBoxes.WithLook("domain", look, RegionBoxes.Box(CodeOwnerRef.ForComponent(MapWindowDriver.OrdersId), "Orders")));
    string domain = RegionBoxes.KeyOf("domain");
    Size ordersSize = canvas.LaidOutBoxes["orders"].Size;
    Size nameSize = canvas.RegionNameSpotOf(domain)!.Value.Size;
    LeftClickAt(window, canvas, canvas.Viewport.ToScreenPoint(canvas.RegionNameSpotOf(domain)!.Value.Center));
    Point anchor = canvas.Viewport.ToScreenPoint(canvas.AnchorSpotOf(domain)!.Value);
    Point toTheRight = canvas.Viewport.ToScreenPoint(new Point(520, 260));

    // When
    DragWithoutReleasing(window, canvas, anchor, toTheRight);
    Rect whileTurned = canvas.LaidOutBoxes[domain];
    Size ordersWhileTurned = canvas.LaidOutBoxes["orders"].Size;
    Size nameWhileTurned = canvas.RegionNameSpotOf(domain)!.Value.Size;
    ReleaseAt(window, canvas, toTheRight);

    // Then
    Assert.True(whileTurned.Height > whileTurned.Width);
    Assert.Equal(new Point(300, 260), whileTurned.Center);
    Assert.Equal(ordersSize, ordersWhileTurned);
    Assert.Equal(nameSize, nameWhileTurned);
    RegionPlaceDto place = Assert.Single(Assert.Single(openSystem.Arrangements));
    Assert.Equal(90, place.Arrangement.Rotation!.Value, 3);
    Assert.Equal(placed, place.Arrangement with { Rotation = null });
  }

  [AvaloniaFact]
  public void DraggingAnEdge_LaysTheRegionOutOnceAFrameAtMost()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out _, out _);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    AddDomainRegion(viewModel);
    RegionArrangementDto placed = new RegionArrangementDto(X: 300, Y: 260, Width: 320, Height: 240);
    RegionLookDto look = new RegionLookDto(RegionShape.Rectangle, false, RegionBoxes.Color, placed, null, null);
    ShowRegions(viewModel, RegionBoxes.WithLook("domain", look, RegionBoxes.Box(CodeOwnerRef.ForComponent(MapWindowDriver.OrdersId), "Orders")));
    string domain = RegionBoxes.KeyOf("domain");
    LeftClickAt(window, canvas, canvas.Viewport.ToScreenPoint(canvas.RegionNameSpotOf(domain)!.Value.Center));
    Point rightSide = canvas.TranslatePoint(canvas.Viewport.ToScreenPoint(new Point(460, 260)), window)!.Value;
    window.MouseMove(rightSide);
    window.MouseDown(rightSide, MouseButton.Left);

    // When
    MoveBeforeAFrame(window, canvas, rightSide + new Point(20, 0));
    MoveBeforeAFrame(window, canvas, rightSide + new Point(40, 0));
    double beforeTheFrame = canvas.LaidOutBoxes[domain].Width;
    DrawAFrame();
    double afterTheFrame = canvas.LaidOutBoxes[domain].Width;

    // Then
    Assert.Equal(360, beforeTheFrame, 3);
    Assert.Equal(400, afterTheFrame, 3);
  }

  [AvaloniaFact]
  public void DraggingAnEdge_ResizesTheRegionButNotBelowItsContents()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out _, out _);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    FakeOpenSystem openSystem = AddDomainRegion(viewModel);
    RegionArrangementDto placed = new RegionArrangementDto(X: 300, Y: 260, Width: 320, Height: 240);
    RegionLookDto look = new RegionLookDto(RegionShape.Rectangle, false, RegionBoxes.Color, placed, null, null);
    ShowRegions(viewModel, RegionBoxes.WithLook("domain", look, RegionBoxes.Box(CodeOwnerRef.ForComponent(MapWindowDriver.OrdersId), "Orders")));
    string domain = RegionBoxes.KeyOf("domain");
    LeftClickAt(window, canvas, canvas.Viewport.ToScreenPoint(canvas.RegionNameSpotOf(domain)!.Value.Center));
    Point rightSide = canvas.Viewport.ToScreenPoint(new Point(460, 260));
    Point wider = canvas.Viewport.ToScreenPoint(new Point(500, 260));
    Point tooNarrow = canvas.Viewport.ToScreenPoint(new Point(310, 260));

    // When
    DragWithoutReleasing(window, canvas, rightSide, wider);
    ReleaseAt(window, canvas, wider);
    DragWithoutReleasing(window, canvas, rightSide, tooNarrow);
    double narrowest = canvas.LaidOutBoxes[domain].Width;
    ReleaseAt(window, canvas, tooNarrow);

    // Then
    Assert.Equal(2, openSystem.Arrangements.Count);
    Assert.Equal(400, openSystem.Arrangements[0].Single().Arrangement.Width!.Value, 3);
    Assert.True(narrowest >= canvas.LaidOutBoxes["orders"].Width);
    Assert.Equal(narrowest, openSystem.Arrangements[1].Single().Arrangement.Width!.Value, 3);
  }

  [AvaloniaFact]
  public void DroppingARegionInAMiddle_MakesTheirEdgesMeetAndMoveTogether()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out _, out _);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    FakeOpenSystem openSystem = AddRingAndCore(viewModel);
    RegionArrangementDto ringPlace = new RegionArrangementDto(X: 260, Y: 260, Width: 460, Height: 460, MiddleWidth: 220, MiddleHeight: 220);
    RegionLookDto emptyRing = new RegionLookDto(RegionShape.Circle, true, RegionBoxes.Color, ringPlace, null, null);
    ShowRegions(viewModel, RegionBoxes.WithLook("ring", emptyRing), CoreAt(620, 260));
    string ring = RegionBoxes.KeyOf("ring");
    string core = RegionBoxes.KeyOf("core");
    Point middle = canvas.Viewport.ToScreenPoint(new Point(260, 260));

    // When
    DragWithoutReleasing(window, canvas, canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[core].Center), middle);
    BoxLook whileOver = canvas.MiddleLookOf(ring);
    ReleaseAt(window, canvas, middle);
    ItemId? surrounded = openSystem.Current.Regions.Single(region => region.Id == ItemId.Parse("ring")).MiddleRegionId;
    ShowRegions(viewModel, RegionBoxes.WithLook("ring", emptyRing with { MiddleRegionId = ItemId.Parse("core") }), RegionBoxes.Circle("core"));
    Rect coreBefore = canvas.LaidOutBoxes[core];
    Point band = canvas.Viewport.ToScreenPoint(canvas.RegionNameSpotOf(ring)!.Value.Center);
    DragWithoutReleasing(window, canvas, band, band + new Vector(50, 30));
    Rect coreWhileDragged = canvas.LaidOutBoxes[core];
    ReleaseAt(window, canvas, band + new Vector(50, 30));

    // Then
    Assert.Equal(BoxLook.DropTarget, whileOver);
    Assert.Equal(ItemId.Parse("core"), surrounded);
    Assert.Equal(220, coreBefore.Width, 3);
    Assert.Equal(new Point(260, 260), coreBefore.Center);
    Assert.Equal(coreBefore.X + (50 / canvas.Viewport.Zoom), coreWhileDragged.X, 3);
    Assert.Equal(ItemId.Parse("ring"), Assert.Single(Assert.Single(openSystem.Arrangements)).RegionId);
  }

  [AvaloniaFact]
  public void DraggingAnInnerLayerAway_LeavesTheOuterOneWhereItIs()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out _, out _);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    FakeOpenSystem openSystem = AddRingAndCore(viewModel);
    RegionArrangementDto ringPlace = new RegionArrangementDto(X: 260, Y: 260, Width: 460, Height: 460, MiddleWidth: 220, MiddleHeight: 220);
    RegionLookDto ringLook = new RegionLookDto(RegionShape.Circle, true, RegionBoxes.Color, ringPlace, null, ItemId.Parse("core"));
    ShowRegions(viewModel, RegionBoxes.WithLook("ring", ringLook), RegionBoxes.Circle("core"));
    string ring = RegionBoxes.KeyOf("ring");
    string core = RegionBoxes.KeyOf("core");
    Rect ringBefore = canvas.LaidOutBoxes[ring];
    Point away = canvas.Viewport.ToScreenPoint(new Point(650, 280));

    // When
    DragWithoutReleasing(window, canvas, canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[core].Center), away);
    Rect ringWhileDragged = canvas.LaidOutBoxes[ring];
    Point coreWhileDragged = canvas.LaidOutBoxes[core].Center;
    ReleaseAt(window, canvas, away);

    // Then
    Assert.Equal(ringBefore, ringWhileDragged);
    Assert.Equal(650, coreWhileDragged.X, 3);
    RegionPlaceDto place = Assert.Single(Assert.Single(openSystem.MovePlaces));
    Assert.Equal(ItemId.Parse("core"), place.RegionId);
    Assert.Equal(650, place.Arrangement.X!.Value, 3);
    Assert.Equal(280, place.Arrangement.Y!.Value, 3);
    Assert.Equal(220, place.Arrangement.Width!.Value, 3);
  }

  [AvaloniaFact]
  public void DraggingTheSharedEdge_ResizesBothAndWritesTheMiddle()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out _, out _);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    FakeOpenSystem openSystem = AddRingAndCore(viewModel);
    RegionArrangementDto ringPlace = new RegionArrangementDto(X: 260, Y: 260, Width: 460, Height: 460, MiddleWidth: 220, MiddleHeight: 220);
    RegionLookDto ringLook = new RegionLookDto(RegionShape.Circle, true, RegionBoxes.Color, ringPlace, null, ItemId.Parse("core"));
    ShowRegions(viewModel, RegionBoxes.WithLook("ring", ringLook), RegionBoxes.Circle("core"));
    string core = RegionBoxes.KeyOf("core");
    LeftClickAt(window, canvas, canvas.Viewport.ToScreenPoint(canvas.RegionNameSpotOf(core)!.Value.Center));
    Point edge = canvas.Viewport.ToScreenPoint(new Point(370, 260));
    Point smaller = canvas.Viewport.ToScreenPoint(new Point(360, 260));

    // When
    DragWithoutReleasing(window, canvas, edge, smaller);
    double coreWidth = canvas.LaidOutBoxes[core].Width;
    ReleaseAt(window, canvas, smaller);

    // Then
    Assert.Equal(200, coreWidth, 3);
    RegionPlaceDto place = Assert.Single(Assert.Single(openSystem.Arrangements));
    Assert.Equal(ItemId.Parse("ring"), place.RegionId);
    Assert.Equal(200, place.Arrangement.MiddleWidth!.Value, 3);
    Assert.Equal(460, place.Arrangement.Width);
  }

  [AvaloniaFact]
  public void AddRegionOnAnEmptyMiddle_PutsItInTheMiddle()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out _);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    FakeOpenSystem openSystem = AddRingAndCore(viewModel);
    RegionArrangementDto ringPlace = new RegionArrangementDto(X: 260, Y: 260, Width: 460, Height: 460, MiddleWidth: 220, MiddleHeight: 220);
    ShowRegions(viewModel, RegionBoxes.WithLook("ring", new RegionLookDto(RegionShape.Circle, true, RegionBoxes.Color, ringPlace, null, null)));
    dialogs.AnswerDialog(dialogViewModel =>
    {
      RegionDialogViewModel dialog = (RegionDialogViewModel)dialogViewModel;
      dialog.IdText = "heart";
      dialog.Name = "Heart";
      return dialog.Confirm();
    });

    // When
    RightClickAt(window, canvas, canvas.Viewport.ToScreenPoint(new Point(260, 260)));
    MenuItem addRegion = canvas.MapMenu!.GetRealizedContainers().OfType<MenuItem>().Single(item => Equals(item.Header, MapText.AddRegion));
    addRegion.Command!.Execute(addRegion.CommandParameter);
    Dispatcher.UIThread.RunJobs();

    // Then
    RegionDto heart = openSystem.Current.Regions.Single(region => region.Id == ItemId.Parse("heart"));
    Assert.Equal(ItemId.Parse("ring"), heart.SurroundedById);
    Assert.Null(heart.ParentId);
    Assert.Empty(heart.Levels.Where(level => level.Arrangement.X is not null));
  }

  [AvaloniaFact]
  public void AddSubRegion_AsksForItsDetailsAndFitsASegmentIntoTheBand()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out _);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    FakeOpenSystem openSystem = AddRingAndCore(viewModel);
    RegionArrangementDto ringPlace = new RegionArrangementDto(X: 260, Y: 260, Width: 460, Height: 460, MiddleWidth: 220, MiddleHeight: 220);
    RegionLookDto ringLook = new RegionLookDto(RegionShape.Circle, true, RegionBoxes.Color, ringPlace, null, null);
    ShowRegions(viewModel, RegionBoxes.WithLook("ring", ringLook));
    string ring = RegionBoxes.KeyOf("ring");
    bool asksForShape = true;
    dialogs.AnswerDialog(dialogViewModel =>
    {
      RegionDialogViewModel dialog = (RegionDialogViewModel)dialogViewModel;
      asksForShape = dialog.AsksForShape;
      dialog.IdText = "ports";
      dialog.Name = "Ports";
      return dialog.Confirm();
    });

    // When
    RunRegionMenuItem(window, canvas, ring, MapText.AddSubRegion);
    RegionDto ports = openSystem.Current.Regions.Single(region => region.Id == ItemId.Parse("ports"));
    ShowRegions(viewModel, RegionBoxes.WithLook("ring", ringLook, SubRegion("ports", 1)));

    // Then
    Assert.False(asksForShape);
    Assert.True(ports.IsSubRegion);
    Assert.Equal(ItemId.Parse("ring"), ports.ParentId);
    RegionOutline segment = canvas.RegionOutlineOf(RegionBoxes.KeyOf("ports"))!;
    Assert.InRange(segment.Sweep, 1, 359);
    Assert.False(segment.Contains(new Point(260, 260)));
  }

  [AvaloniaFact]
  public void AddSubRegion_ThatDoesntFit_GrowsTheRegionWithoutSavingASize()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out _, out _);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    FakeOpenSystem openSystem = AddRingAndCore(viewModel);
    RegionArrangementDto small = new RegionArrangementDto(X: 260, Y: 260, Width: 150, Height: 60);
    RegionLookDto look = new RegionLookDto(RegionShape.Rectangle, false, RegionBoxes.Color, small, null, null);
    ShowRegions(viewModel, RegionBoxes.WithLook("core", look));
    string core = RegionBoxes.KeyOf("core");
    double widthBefore = canvas.LaidOutBoxes[core].Width;

    // When
    CodeBoxDto orders = RegionBoxes.Box(CodeOwnerRef.ForComponent(MapWindowDriver.OrdersId), "Orders");
    ShowRegions(viewModel, RegionBoxes.WithLook("core", look, SubRegion("ports", 1, orders), SubRegion("adapters", 2)));

    // Then
    Assert.True(canvas.LaidOutBoxes[core].Width > widthBefore);
    Assert.Equal(260, canvas.LaidOutBoxes[core].Center.X, 3);
    Assert.Empty(openSystem.Arrangements);
  }

  [AvaloniaFact]
  public void DraggingASubRegion_ReordersInsideAndFreesOutside()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out _, out _);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    FakeOpenSystem openSystem = AddRingAndCore(viewModel);
    openSystem.AddSubRegion(ItemId.Parse("ports"), "Ports", null, null, ItemId.Parse("core"), CodeScopeRef.ForSystem());
    openSystem.AddSubRegion(ItemId.Parse("adapters"), "Adapters", null, null, ItemId.Parse("core"), CodeScopeRef.ForSystem());
    ShowRegions(viewModel, DividedCore(0.5, 0.5));
    string ports = RegionBoxes.KeyOf("ports");
    string adapters = RegionBoxes.KeyOf("adapters");
    Point portsName = canvas.Viewport.ToScreenPoint(canvas.RegionNameSpotOf(ports)!.Value.Center);
    Rect adaptersBefore = canvas.LaidOutBoxes[adapters];
    Point endOfAdapters = canvas.Viewport.ToScreenPoint(new Point(adaptersBefore.Right - 10, adaptersBefore.Center.Y));
    Point outside = canvas.Viewport.ToScreenPoint(new Point(300, 480));

    // When
    DragWithoutReleasing(window, canvas, portsName, endOfAdapters);
    Rect adaptersWhileDragged = canvas.LaidOutBoxes[adapters];
    ReleaseAt(window, canvas, endOfAdapters);
    ShowRegions(viewModel, DividedCore(0.5, 0.5));
    DragWithoutReleasing(window, canvas, portsName + new Vector(0, 30), outside);
    ReleaseAt(window, canvas, outside);

    // Then
    Assert.True(adaptersWhileDragged.X < adaptersBefore.X);
    Assert.Equal((ItemId.Parse("ports"), ItemId.Parse("adapters")), Assert.Single(openSystem.SubRegionMoves));
    RegionPlaceDto place = Assert.Single(Assert.Single(openSystem.MovePlaces));
    Assert.Equal(ItemId.Parse("ports"), place.RegionId);
    Assert.Null(place.Arrangement.Share);
    Assert.Null(openSystem.Current.Regions.Single(region => region.Id == ItemId.Parse("ports")).ParentId);
  }

  [AvaloniaFact]
  public void DraggingABorder_ChangesBothShares()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out _, out _);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    FakeOpenSystem openSystem = AddRingAndCore(viewModel);
    ShowRegions(viewModel, DividedCore(0.4, 0.4));
    string ports = RegionBoxes.KeyOf("ports");
    LeftClickAt(window, canvas, canvas.Viewport.ToScreenPoint(canvas.RegionNameSpotOf(ports)!.Value.Center));
    Rect portsBefore = canvas.LaidOutBoxes[ports];
    Rect coreBefore = canvas.LaidOutBoxes[RegionBoxes.KeyOf("core")];
    Point border = canvas.Viewport.ToScreenPoint(new Point(portsBefore.Right, portsBefore.Bottom - 15));
    Point moved = canvas.Viewport.ToScreenPoint(new Point(portsBefore.Right + (coreBefore.Width / 20), portsBefore.Bottom - 15));

    // When
    DragWithoutReleasing(window, canvas, border, moved);
    double portsWhileDragged = canvas.LaidOutBoxes[ports].Width;
    ReleaseAt(window, canvas, moved);

    // Then
    Assert.Equal(portsBefore.Width + (coreBefore.Width / 20), portsWhileDragged, 1);
    IReadOnlyList<RegionPlaceDto> places = Assert.Single(openSystem.Arrangements);
    Assert.Equal(new[] { "ports", "adapters" }, places.Select(place => place.RegionId.Value));
    Assert.Equal(0.45, places[0].Arrangement.Share!.Value, 2);
    Assert.Equal(0.35, places[1].Arrangement.Share!.Value, 2);
  }

  [AvaloniaFact]
  public void MakeSubRegion_AndShareEqually_FromTheMenu()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out _, out _);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    FakeOpenSystem openSystem = AddRingAndCore(viewModel);
    openSystem.AddRegion(ItemId.Parse("inner"), "Inner", null, RegionShape.Circle, false, null, ItemId.Parse("core"), null, CodeScopeRef.ForSystem(), null);
    ShowRegions(viewModel, RegionBoxes.Circle("core", RegionBoxes.Circle("inner")));

    // When
    RunRegionMenuItem(window, canvas, RegionBoxes.KeyOf("inner"), MapText.MakeSubRegion);
    bool isSubRegion = openSystem.Current.Regions.Single(region => region.Id == ItemId.Parse("inner")).IsSubRegion;
    ShowRegions(viewModel, DividedCore(null, null));
    RunRegionMenuItem(window, canvas, RegionBoxes.KeyOf("core"), MapText.ShareEqually);

    // Then
    Assert.True(isSubRegion);
    Assert.Null(Assert.Single(openSystem.EqualShares));
  }

  private static CodeBoxDto SubRegion(string id, int order, params CodeBoxDto[] children)
  {
    RegionLookDto look = new RegionLookDto(null, false, RegionBoxes.Color, new RegionArrangementDto(), order, null);
    return RegionBoxes.WithLook(id, look, children);
  }

  // A solid rectangle cut into Ports and Adapters, with these shares.
  private static CodeBoxDto DividedCore(double? portsShare, double? adaptersShare)
  {
    RegionArrangementDto place = new RegionArrangementDto(X: 300, Y: 200, Width: 560, Height: 160);
    RegionLookDto core = new RegionLookDto(RegionShape.Rectangle, false, RegionBoxes.Color, place, null, null);
    RegionLookDto ports = new RegionLookDto(null, false, RegionBoxes.Color, new RegionArrangementDto(Share: portsShare), 1, null);
    RegionLookDto adapters = new RegionLookDto(null, false, RegionBoxes.Color, new RegionArrangementDto(Share: adaptersShare), 2, null);
    return RegionBoxes.WithLook("core", core, RegionBoxes.WithLook("ports", ports), RegionBoxes.WithLook("adapters", adapters));
  }

  private static CodeBoxDto CoreAt(double x, double y)
  {
    RegionLookDto look = new RegionLookDto(RegionShape.Circle, false, RegionBoxes.Color, new RegionArrangementDto(X: x, Y: y), null, null);
    return RegionBoxes.WithLook("core", look);
  }

  private static FakeOpenSystem AddRingAndCore(MainWindowViewModel viewModel)
  {
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    openSystem.AddRegion(ItemId.Parse("ring"), "Ring", null, RegionShape.Circle, true, null, null, null, CodeScopeRef.ForSystem(), null);
    openSystem.AddRegion(ItemId.Parse("core"), "Core", null, RegionShape.Circle, false, null, null, null, CodeScopeRef.ForSystem(), null);
    return openSystem;
  }

  private static void RunRegionMenuItem(MainWindow window, MapCanvas canvas, string regionKey, string header)
  {
    RightClickAt(window, canvas, canvas.Viewport.ToScreenPoint(canvas.RegionNameSpotOf(regionKey)!.Value.Center));
    MenuItem item = canvas.BoxMenu!.GetRealizedContainers().OfType<MenuItem>().Single(candidate => Equals(candidate.Header, header));
    item.Command!.Execute(item.CommandParameter);
    canvas.BoxMenu.Close();
    Dispatcher.UIThread.RunJobs();
  }

  private static CodeBoxRef OrdersNode => CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(MapWindowDriver.OrdersId));

  private static FakeOpenSystem AddDomainRegion(MainWindowViewModel viewModel)
  {
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    openSystem.AddRegion(ItemId.Parse("domain"), "Domain", null, RegionShape.Circle, false, null, null, null, CodeScopeRef.ForSystem(), null);
    return openSystem;
  }

  private static void DragWithoutReleasing(MainWindow window, MapCanvas canvas, Point from, Point to)
  {
    window.MouseMove(canvas.TranslatePoint(from, window)!.Value);
    window.MouseDown(canvas.TranslatePoint(from, window)!.Value, MouseButton.Left);
    window.MouseMove(canvas.TranslatePoint((from + to) / 2, window)!.Value, RawInputModifiers.LeftMouseButton);
    Dispatcher.UIThread.RunJobs();
    window.MouseMove(canvas.TranslatePoint(to, window)!.Value, RawInputModifiers.LeftMouseButton);
    Dispatcher.UIThread.RunJobs();
  }

  // The window's own MouseMove draws a frame each time, so this tells the canvas itself.
  private static void MoveBeforeAFrame(MainWindow window, MapCanvas canvas, Point windowPoint)
  {
    Pointer pointer = new Pointer(0, PointerType.Mouse, true);
    PointerPointProperties pressed = new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.Other);
    canvas.RaiseEvent(new PointerEventArgs(InputElement.PointerMovedEvent, canvas, pointer, window, windowPoint, 0, pressed, KeyModifiers.None));
  }

  private static void DrawAFrame()
  {
    AvaloniaHeadlessPlatform.ForceRenderTimerTick();
    Dispatcher.UIThread.RunJobs();
  }

  private static void ReleaseAt(MainWindow window, MapCanvas canvas, Point canvasPoint)
  {
    window.MouseUp(canvas.TranslatePoint(canvasPoint, window)!.Value, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
  }

  // Shows these region boxes on the System level, as if Core had placed them there.
  private static void ShowRegions(MainWindowViewModel viewModel, params CodeBoxDto[] boxes)
  {
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.Level.OpenSystem;
    openSystem.ScriptCodeMap(CodeScopeRef.ForSystem(), RegionBoxes.Map(boxes));
    viewModel.Map.Level.Refresh();
    Dispatcher.UIThread.RunJobs();
  }

  private static Avalonia.Media.Color ColorOf(Avalonia.Media.IBrush brush) => ((Avalonia.Media.ISolidColorBrush)brush).Color;

  private static void LeftClickAt(MainWindow window, MapCanvas canvas, Point canvasPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Left);
    window.MouseUp(windowPoint, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
  }

  private static void RightClickAt(MainWindow window, MapCanvas canvas, Point canvasPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Right);
    window.MouseUp(windowPoint, MouseButton.Right);
    Dispatcher.UIThread.RunJobs();
  }

  [AvaloniaFact]
  public void EditRenameAndColor_FromTheMenu_ChangeTheRegion()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out _);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    FakeOpenSystem openSystem = AddRingAndCore(viewModel);
    ShowRegions(viewModel, CoreAt(300, 300));
    RegionColor blue = RegionColor.Parse("#AEC6F6");
    dialogs.AnswerDialog(dialogViewModel =>
    {
      RegionDialogViewModel dialog = (RegionDialogViewModel)dialogViewModel;
      dialog.SelectedShape = dialog.Shapes.Single(choice => choice.Shape == RegionShape.Octagon);
      return dialog.Confirm();
    });
    dialogs.AnswerDialog(dialogViewModel =>
    {
      RegionColorDialogViewModel dialog = (RegionColorDialogViewModel)dialogViewModel;
      dialog.Color.Color = blue;
      return dialog.Confirm();
    });
    dialogs.AnswerDialog(dialogViewModel =>
    {
      RenameRegionDialogViewModel dialog = (RenameRegionDialogViewModel)dialogViewModel;
      dialog.Name = "Heart";
      return dialog.Confirm();
    });

    // When
    RunRegionMenuItem(window, canvas, RegionBoxes.KeyOf("core"), MapText.EditRegion);
    RunRegionMenuItem(window, canvas, RegionBoxes.KeyOf("core"), MapText.RegionColor);
    RunRegionMenuItem(window, canvas, RegionBoxes.KeyOf("core"), MapText.RenameRegion);

    // Then
    RegionDto core = openSystem.Current.Regions.Single(region => region.Id == ItemId.Parse("core"));
    Assert.Equal(("Heart", RegionShape.Octagon, blue), (core.Name, core.Shape, core.Color));
  }

  [AvaloniaFact]
  public void TheRegionColorDialog_ShowsTheRegionsColor()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.AddRegion(ItemId.Parse("core"), "Core", null, RegionShape.Circle, false, null, null, null, CodeScopeRef.ForSystem(), null);
    RegionDto core = openSystem.Current.Regions[0];
    RegionColorDialog dialog = new RegionColorDialog(new RegionColorDialogViewModel(openSystem, core));

    // When
    dialog.Show();
    Dispatcher.UIThread.RunJobs();

    // Then
    RegionColorField field = dialog.GetVisualDescendants().OfType<RegionColorField>().Single();
    Assert.Equal(core.Color, ((RegionColorFieldViewModel)field.DataContext!).Color);
    dialog.Close();
  }

  [AvaloniaTheory]
  [InlineData(Key.Delete, PhysicalKey.Delete)]
  [InlineData(Key.Back, PhysicalKey.Backspace)]
  public void Delete_RemovesTheRegionAndKeepsItsNodes(Key key, PhysicalKey physicalKey)
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out _);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    FakeOpenSystem openSystem = AddRingAndCore(viewModel);
    ShowRegions(viewModel, CoreAt(300, 300));
    int components = openSystem.Current.Components.Count;
    LeftClickAt(window, canvas, canvas.Viewport.ToScreenPoint(canvas.RegionNameSpotOf(RegionBoxes.KeyOf("core"))!.Value.Center));

    // When
    window.KeyPress(key, RawInputModifiers.None, physicalKey, null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Empty(dialogs.ConfirmQuestionsAsked);
    Assert.Equal(ItemId.Parse("ring"), Assert.Single(openSystem.Current.Regions).Id);
    Assert.Equal(components, openSystem.Current.Components.Count);
  }
}
