using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class ExpandTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("api"));
  private static readonly CodeScopeRef ApiScope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(Api));
  private static readonly CodeBoxRef Order = CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Shop.Order"));
  private static readonly CodeBoxRef Save = CodeBoxRef.ForNode(Api, CodeKey.Parse("M:Shop.Order.Save"));

  [AvaloniaFact]
  public void ExpandFromMenu_ShowsChildrenInsideTheBox()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out MainWindow window, out _);
    Point orderCenter = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(Order)].Center);

    // When
    Point windowPoint = canvas.TranslatePoint(orderCenter, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Right);
    window.MouseUp(windowPoint, MouseButton.Right);
    Dispatcher.UIThread.RunJobs();
    MenuItem expand = canvas.BoxMenu!.GetRealizedContainers().OfType<MenuItem>().Single(item => Equals(item.Header, MapText.Expand));
    expand.Command!.Execute(expand.CommandParameter);
    Dispatcher.UIThread.RunJobs();

    // Then
    Rect order = canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(Order)];
    Rect save = canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(Save)];
    Assert.True(order.Contains(save));
  }

  [AvaloniaFact]
  public void ClickToggle_ExpandsAndCollapses()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out MainWindow window, out _);
    string orderKey = MapBoxViewModel.KeyOf(Order);

    // When
    ClickAt(window, canvas, canvas.ToggleSpotOf(orderKey)!.Value.Center);
    bool isShownAfterExpand = canvas.LaidOutBoxes.ContainsKey(MapBoxViewModel.KeyOf(Save));
    ClickAt(window, canvas, canvas.ToggleSpotOf(orderKey)!.Value.Center);

    // Then
    Assert.True(isShownAfterExpand);
    Assert.False(canvas.LaidOutBoxes.ContainsKey(MapBoxViewModel.KeyOf(Save)));
  }

  [AvaloniaFact]
  public void ExpandedBox_KeepsItsFillInTheHeader_AndIsTransparentBehindItsChildren()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out MainWindow window, out _);
    string orderKey = MapBoxViewModel.KeyOf(Order);
    IBrush closedContentFill = canvas.ContentFillOf(orderKey);
    Rect? closedHeader = canvas.HeaderSpotOf(orderKey);

    // When
    ClickAt(window, canvas, canvas.ToggleSpotOf(orderKey)!.Value.Center);

    // Then
    Rect order = canvas.LaidOutBoxes[orderKey];
    Rect save = canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(Save)];
    Rect header = canvas.HeaderSpotOf(orderKey)!.Value;
    Assert.Same(MapCanvas.OwnedBoxFill, closedContentFill);
    Assert.Null(closedHeader);
    Assert.Same(MapCanvas.OwnedBoxFill, canvas.FillOf(orderKey));
    Assert.Same(MapCanvas.ExpandedBoxFill, canvas.ContentFillOf(orderKey));
    Assert.Equal(0, ((ISolidColorBrush)MapCanvas.ExpandedBoxFill).Color.A);
    Assert.Equal(order.TopLeft, header.TopLeft);
    Assert.Equal(order.Width, header.Width);
    Assert.True(header.Bottom <= save.Top);
    Assert.Same(MapCanvas.OwnedBoxFill, canvas.FillOf(MapBoxViewModel.KeyOf(Save)));
  }

  [AvaloniaFact]
  public void Expand_LeavesTheSameGapUnderTheHeaderAsAtTheSides()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out MainWindow window, out _);
    string orderKey = MapBoxViewModel.KeyOf(Order);

    // When
    ClickAt(window, canvas, canvas.ToggleSpotOf(orderKey)!.Value.Center);

    // Then
    Rect order = canvas.LaidOutBoxes[orderKey];
    Rect save = canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(Save)];
    Rect header = canvas.HeaderSpotOf(orderKey)!.Value;
    double sideGap = save.Left - order.Left;
    double topGap = save.Top - header.Bottom;
    Assert.Equal(sideGap, topGap);
  }

  [AvaloniaFact]
  public void DragABoxInsideAnExpandedBox_MovesItWithinThatBox()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out MainWindow window, out _);
    string orderKey = MapBoxViewModel.KeyOf(Order);
    string saveKey = MapBoxViewModel.KeyOf(Save);
    ClickAt(window, canvas, canvas.ToggleSpotOf(orderKey)!.Value.Center);
    Rect saveBefore = canvas.LaidOutBoxes[saveKey];
    Vector screenDistance = new Vector(120, 80);

    // When
    DragFrom(window, canvas, canvas.Viewport.ToScreenPoint(saveBefore.Center), screenDistance);

    // Then
    Rect saveAfter = canvas.LaidOutBoxes[saveKey];
    Vector mapDistance = screenDistance / canvas.Viewport.Zoom;
    Assert.Equal(saveBefore.TopLeft + mapDistance, saveAfter.TopLeft);
    Assert.True(canvas.LaidOutBoxes[orderKey].Contains(saveAfter));
  }

  [AvaloniaFact]
  public void CtrlE_ExpandsTheSelectedBox()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out MainWindow window, out MainWindowViewModel viewModel);
    viewModel.Map!.Level.Selection.Replace(viewModel.Map.Level.Boxes[0]);
    canvas.Focus();

    // When
    window.KeyPress(Key.E, RawInputModifiers.Control, PhysicalKey.E, "e");
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.True(canvas.LaidOutBoxes.ContainsKey(MapBoxViewModel.KeyOf(Save)));
  }

  [AvaloniaFact]
  public void ClosedTypeBox_ShowsWhatItInheritsAndImplements_InItsTopHalf()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out _, out _);
    string orderKey = MapBoxViewModel.KeyOf(Order);

    // When
    Rect? spot = canvas.BaseTypesSpotOf(orderKey);

    // Then
    Rect order = canvas.LaidOutBoxes[orderKey];
    Assert.Equal("inherits Entity; implements IOrder", canvas.BaseTypesTextOf(orderKey));
    Assert.NotNull(spot);
    Assert.True(order.Contains(spot.Value));
    Assert.True(spot.Value.Top < order.Center.Y + order.Height / 4);
  }

  [AvaloniaFact]
  public void ExpandedTypeBox_StillShowsItsBaseTypes_InItsHeaderAboveItsChildren()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out MainWindow window, out _);
    string orderKey = MapBoxViewModel.KeyOf(Order);

    // When
    ClickAt(window, canvas, canvas.ToggleSpotOf(orderKey)!.Value.Center);
    Rect? spot = canvas.BaseTypesSpotOf(orderKey);

    // Then
    Rect order = canvas.LaidOutBoxes[orderKey];
    Rect save = canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(Save)];
    Assert.NotNull(spot);
    Assert.True(order.Contains(spot.Value));
    Assert.True(spot.Value.Bottom <= save.Top);
  }

  [AvaloniaFact]
  public void CollapsingARegion_HidesItsNodesInThatWindowOnly()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    openSystem.AddRegion(ItemId.Parse("domain"), "Domain", null, RegionShape.Circle, false, null, null, null, CodeScopeRef.ForSystem(), null);
    openSystem.AnswerCodeMap(DomainRegionFor);
    viewModel.Session.OpenWindow(viewModel, MapPlace.SystemLevel);
    viewModel.Map.Level.Refresh();
    Dispatcher.UIThread.RunJobs();
    MainWindow other = Assert.Single(window.OpenedWindows);
    other.UpdateLayout();
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    MapCanvas otherCanvas = MapWindowDriver.CanvasOf(other);
    string domain = RegionBoxes.KeyOf("domain");
    double openWidth = canvas.LaidOutBoxes[domain].Width;

    // When
    ClickAt(window, canvas, canvas.ToggleSpotOf(domain)!.Value.Center);
    ((MainWindowViewModel)other.DataContext!).Map!.Level.Refresh();
    Dispatcher.UIThread.RunJobs();
    bool isHidden = !canvas.LaidOutBoxes.ContainsKey(MapWindowDriver.OrdersId.Value);
    bool isShownInTheOther = otherCanvas.LaidOutBoxes.ContainsKey(MapWindowDriver.OrdersId.Value);
    double closedWidth = canvas.LaidOutBoxes[domain].Width;
    ClickAt(window, canvas, canvas.ToggleSpotOf(domain)!.Value.Center);

    // Then
    Assert.True(isHidden);
    Assert.True(isShownInTheOther);
    Assert.True(closedWidth < openWidth);
    Assert.True(canvas.LaidOutBoxes[domain].Contains(canvas.LaidOutBoxes[MapWindowDriver.OrdersId.Value]));
  }

  [AvaloniaFact]
  public void CollapsingARegion_FromItsMenu_LeavesOnlyItsAnchorToDrag()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    openSystem.AddRegion(ItemId.Parse("domain"), "Domain", null, RegionShape.Circle, false, null, null, null, CodeScopeRef.ForSystem(), null);
    openSystem.AnswerCodeMap(DomainRegionFor);
    viewModel.Map.Level.Refresh();
    Dispatcher.UIThread.RunJobs();
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    string domain = RegionBoxes.KeyOf("domain");
    viewModel.Map.Level.Selection.Replace(viewModel.Map.Level.Boxes.Single(box => box.Key == domain));

    // When
    viewModel.Map.Level.BoxMenuItems.Single(item => item.Header == MapText.Collapse).Command.Execute(null);
    Dispatcher.UIThread.RunJobs();
    Rect closed = canvas.LaidOutBoxes[domain];
    Point edge = new Point(closed.Right, closed.Center.Y);
    DragFrom(window, canvas, canvas.Viewport.ToScreenPoint(edge), new Vector(60, 0));

    // Then
    Assert.Contains(viewModel.Map.Level.BoxMenuItems, item => item.Header == MapText.Expand);
    Assert.NotNull(canvas.AnchorSpotOf(domain));
    Assert.DoesNotContain(openSystem.Arrangements.SelectMany(places => places), place => place.Arrangement.Width is not null);
  }

  private static CodeMapDto DomainRegionFor(CodeMapRequest request)
  {
    bool isClosed = request.Collapsed?.Any(box => box.Owner.RegionId is not null) == true;
    CodeBoxDto orders = RegionBoxes.Box(CodeOwnerRef.ForComponent(MapWindowDriver.OrdersId), "Orders");
    CodeBoxDto domain = isClosed ? RegionBoxes.Circle("domain") : RegionBoxes.Circle("domain", orders);
    return RegionBoxes.Map(domain with { IsExpanded = !isClosed });
  }

  private static void DragFrom(MainWindow window, MapCanvas canvas, Point canvasPoint, Vector distance)
  {
    Point start = canvas.TranslatePoint(canvasPoint, window)!.Value;
    Point end = start + distance;
    window.MouseDown(start, MouseButton.Left);
    window.MouseMove(start + (distance / 2), RawInputModifiers.LeftMouseButton);
    window.MouseMove(end, RawInputModifiers.LeftMouseButton);
    window.MouseUp(end, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
  }

  private static void ClickAt(MainWindow window, MapCanvas canvas, Point mapPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvas.Viewport.ToScreenPoint(mapPoint), window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Left);
    window.MouseUp(windowPoint, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
  }

  // The fake answers the order box closed, or holding Save once it's asked to expand it.
  private static MapCanvas ShowApiLevel(out MainWindow window, out MainWindowViewModel viewModel)
  {
    ScriptedDialogService dialogs = new ScriptedDialogService();
    viewModel = TestWindows.NewPrimary(dialogs);
    window = new MainWindow(viewModel);
    window.Show();
    dialogs.AnswerDialog(dialogViewModel =>
    {
      NewSystemDialogViewModel dialog = (NewSystemDialogViewModel)dialogViewModel;
      dialog.IdText = "shop";
      dialog.Name = "Shop";
      return dialog.Confirm();
    });
    window.FindControl<MenuItem>(MainWindow.NewSystemMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    openSystem.AnswerCodeMap(request => MapFor(request));
    viewModel.Map.OpenCode(ApiScope);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }

  private static CodeMapDto MapFor(CodeMapRequest request)
  {
    CodeBoxDto save = new CodeBoxDto(Save, "Save()", "«method»", CodeNodeKind.Member, CodeOwnership.Viewed, false, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    bool isExpanded = request.Expanded.Contains(Order);
    IReadOnlyList<CodeBoxDto> children = isExpanded ? new[] { save } : Array.Empty<CodeBoxDto>();
    BaseTypesDto baseTypes = new BaseTypesDto(new[] { "Entity" }, new[] { "IOrder" });
    CodeBoxDto order = new CodeBoxDto(Order, "Order", "«class»", CodeNodeKind.Type, CodeOwnership.Viewed, true, isExpanded, false, children, null, null, false, baseTypes);
    return new CodeMapDto(new[] { order }, Array.Empty<CodeLineDto>(), new[] { new CodeCrumbDto("Orders API", ApiScope) });
  }
}
