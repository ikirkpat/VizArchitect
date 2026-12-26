using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class SelectionTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");

  [AvaloniaFact]
  public void CtrlDragOnEmptySpace_SelectsEveryFullyEnclosedBoxAndNoLines()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemInOrders(window, viewModel, dialogs, new[] { PackageLink("web", "domain") }, "web", "domain");
    MapCanvas canvas = CanvasOf(window);
    Rect aroundEveryBox = ScreenAreaAroundBoxes(canvas);

    // When
    DragFrom(window, canvas, aroundEveryBox.TopLeft, aroundEveryBox.BottomRight, RawInputModifiers.Control);

    // Then
    MapLevelViewModel level = canvas.Level!;
    Assert.Equal(new[] { "domain", "web" }, level.Selection.ShownBoxes().Select(box => box.Key).Order());
    Assert.Empty(level.Selection.ShownLines());
    Assert.Equal(BoxLook.Selected, canvas.LookOf("web"));
    Assert.Equal(BoxLook.Selected, canvas.LookOf("domain"));
  }

  [AvaloniaTheory]
  [InlineData(10, true)]
  [InlineData(-10, false)]
  public void CtrlDrag_SelectsARegionOnlyWhenItsWholeOutlineIsInside(double margin, bool isSelected)
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out _, out _);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    RegionArrangementDto place = new RegionArrangementDto(X: 700, Y: 350, Width: 200, Height: 200);
    RegionLookDto look = new RegionLookDto(RegionShape.Circle, false, RegionBoxes.Color, place, null, null);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    openSystem.ScriptCodeMap(CodeScopeRef.ForSystem(), RegionBoxes.Map(RegionBoxes.WithLook("domain", look)));
    viewModel.Map.Level.Refresh();
    Dispatcher.UIThread.RunJobs();
    Point topLeft = canvas.Viewport.ToScreenPoint(new Point(590, 240));
    Point bottomRight = canvas.Viewport.ToScreenPoint(new Point(800 + margin, 450 + margin));

    // When
    DragFrom(window, canvas, topLeft, bottomRight, RawInputModifiers.Control);

    // Then
    Assert.Equal(isSelected, canvas.Level!.Selection.ShownBoxes().Any(box => box.Key == RegionBoxes.KeyOf("domain")));
  }

  [AvaloniaFact]
  public void CtrlShiftDrag_AddsToTheSelection()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemInOrders(window, viewModel, dialogs, new[] { PackageLink("web", "domain") }, "web", "domain");
    MapCanvas canvas = CanvasOf(window);
    ClickAt(window, canvas, LineMiddle(canvas), RawInputModifiers.None);
    Rect aroundEveryBox = ScreenAreaAroundBoxes(canvas);

    // When
    DragFrom(window, canvas, aroundEveryBox.TopLeft, aroundEveryBox.BottomRight, RawInputModifiers.Control | RawInputModifiers.Shift);

    // Then
    MapLevelViewModel level = canvas.Level!;
    Assert.Equal(2, level.Selection.ShownBoxes().Count);
    Assert.Single(level.Selection.ShownLines());
  }

  [AvaloniaFact]
  public void CtrlClick_TogglesABoxAndALine()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemInOrders(window, viewModel, dialogs, new[] { PackageLink("web", "domain") }, "web", "domain");
    MapCanvas canvas = CanvasOf(window);
    ClickAt(window, canvas, BoxCenter(canvas, "web"), RawInputModifiers.None);

    // When
    ClickAt(window, canvas, BoxCenter(canvas, "domain"), RawInputModifiers.Control);
    ClickAt(window, canvas, LineMiddle(canvas), RawInputModifiers.Control);
    ClickAt(window, canvas, BoxCenter(canvas, "web"), RawInputModifiers.Control);

    // Then
    MapLevelViewModel level = canvas.Level!;
    Assert.Equal(new[] { "domain" }, level.Selection.ShownBoxes().Select(box => box.Key));
    Assert.Single(level.Selection.ShownLines());
    Assert.Equal(LineLook.Selected, canvas.LineLookOf(level.Lines[0]));
  }

  [AvaloniaFact]
  public void PlainDragOnEmptySpace_StillPans()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemInOrders(window, viewModel, dialogs, Array.Empty<IntegrationDto>(), "web");
    MapCanvas canvas = CanvasOf(window);
    Vector panBefore = canvas.Viewport.Pan;
    Point emptySpace = new Point(canvas.Bounds.Width - 20, canvas.Bounds.Height - 20);
    Vector distance = new Vector(-50, 0);

    // When
    DragFrom(window, canvas, emptySpace, emptySpace + distance, RawInputModifiers.None);

    // Then
    Assert.Equal(panBefore + distance, canvas.Viewport.Pan);
    Assert.True(canvas.Level!.Selection.IsEmpty);
  }

  [AvaloniaFact]
  public void DragOneOfSeveralSelectedBoxes_MovesThemAll()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemInOrders(window, viewModel, dialogs, Array.Empty<IntegrationDto>(), "web", "domain");
    MapCanvas canvas = CanvasOf(window);
    canvas.Level!.Selection.Replace(new[] { "web", "domain" }, Array.Empty<MapLineViewModel>());
    Rect webBefore = canvas.LaidOutBoxes["web"];
    Rect domainBefore = canvas.LaidOutBoxes["domain"];
    Point start = BoxCenter(canvas, "web");
    Vector screenDistance = new Vector(120, 60);

    // When
    DragFrom(window, canvas, start, start + screenDistance, RawInputModifiers.None);

    // Then
    Vector mapDistance = screenDistance / canvas.Viewport.Zoom;
    Assert.Equal(webBefore.TopLeft + mapDistance, canvas.LaidOutBoxes["web"].TopLeft);
    Assert.Equal(domainBefore.TopLeft + mapDistance, canvas.LaidOutBoxes["domain"].TopLeft);
    Assert.Equal(new[] { "domain", "web" }, canvas.Level.Selection.ShownBoxes().Select(box => box.Key).Order());
  }

  [AvaloniaFact]
  public void LinesJoinedToAnySelectedBox_AreHighlighted()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemInOrders(window, viewModel, dialogs, new[] { PackageLink("web", "domain"), PackageLink("api", "data") }, "web", "domain", "api", "data");
    MapCanvas canvas = CanvasOf(window);

    // When
    canvas.Level!.Selection.Replace(new[] { "web", "data" }, Array.Empty<MapLineViewModel>());
    window.UpdateLayout();

    // Then
    Assert.Equal(2, canvas.Level.Lines.Count);
    Assert.All(canvas.Level.Lines, line => Assert.Equal(LineLook.Connected, canvas.LineLookOf(line)));
  }

  private static Rect ScreenAreaAroundBoxes(MapCanvas canvas)
  {
    Rect mapArea = canvas.LaidOutBoxes.Values.Aggregate((first, second) => first.Union(second));
    Point topLeft = canvas.Viewport.ToScreenPoint(mapArea.TopLeft);
    Point bottomRight = canvas.Viewport.ToScreenPoint(mapArea.BottomRight);
    return new Rect(topLeft, bottomRight).Inflate(10);
  }

  private static Point BoxCenter(MapCanvas canvas, string key)
  {
    return canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[key].Center);
  }

  private static Point LineMiddle(MapCanvas canvas)
  {
    return canvas.Viewport.ToScreenPoint(LinkGeometry.LabelSpot(canvas.DrawnLines[0].Ends));
  }

  private static void ClickAt(MainWindow window, MapCanvas canvas, Point canvasPoint, RawInputModifiers modifiers)
  {
    Point windowPoint = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Left, modifiers);
    window.MouseUp(windowPoint, MouseButton.Left, modifiers);
    Dispatcher.UIThread.RunJobs();
  }

  private static void DragFrom(MainWindow window, MapCanvas canvas, Point canvasStart, Point canvasEnd, RawInputModifiers modifiers)
  {
    Point start = canvas.TranslatePoint(canvasStart, window)!.Value;
    Point end = canvas.TranslatePoint(canvasEnd, window)!.Value;
    RawInputModifiers held = modifiers | RawInputModifiers.LeftMouseButton;
    window.MouseDown(start, MouseButton.Left, modifiers);
    window.MouseMove(start + ((end - start) / 2), held);
    window.MouseMove(end, held);
    window.MouseUp(end, MouseButton.Left, modifiers);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }

  private static IntegrationDto PackageLink(string sourceId, string targetId)
  {
    LinkEndRef source = LinkEndRef.ForBuildUnit(OrdersId, ItemId.Parse(sourceId));
    LinkEndRef target = LinkEndRef.ForBuildUnit(OrdersId, ItemId.Parse(targetId));
    IntegrationRef link = new IntegrationRef(
      source,
      ItemId.Parse("package-manager"),
      target,
      ItemId.Parse("package"),
      ItemId.Parse("package-reference"));

    return new IntegrationDto(link, "package reference", false);
  }

  private static MapCanvas CanvasOf(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }

  private static MainWindowViewModel NewMainWindowViewModel(ScriptedDialogService dialogs)
  {
    FakeSystemSessions sessions = new FakeSystemSessions();
    return TestWindows.NewPrimary(dialogs, sessions);
  }

  // Starts a system with the Orders component and these build units and links, and shows the
  // component's level.
  private static FakeOpenSystem StartSystemInOrders(
    MainWindow window,
    MainWindowViewModel viewModel,
    ScriptedDialogService dialogs,
    IntegrationDto[] links,
    params string[] buildUnitIds)
  {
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
    foreach (string buildUnitId in buildUnitIds)
    {
      openSystem.AddBuildUnit(OrdersId, ItemId.Parse(buildUnitId), buildUnitId, null, null, null);
    }

    openSystem.StartWithIntegrations(links);
    viewModel.Map.OpenComponent(OrdersId);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    return openSystem;
  }
}
