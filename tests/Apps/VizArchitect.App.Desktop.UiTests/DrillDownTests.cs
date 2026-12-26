using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class DrillDownTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("api"));
  private static readonly CodeScopeRef ApiScope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(Api));
  private static readonly CodeCrumbDto[] ApiPath = { new CodeCrumbDto("Orders API", ApiScope) };

  [AvaloniaFact]
  public void DoubleClickAComponent_ShowsItsBuildUnits()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithOrdersAndItsApi(window, viewModel, dialogs);
    MapCanvas canvas = CanvasOf(window);
    Point ordersCenter = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[OrdersId.Value].Center);
    int pendingChangesBefore = ((FakeOpenSystem)viewModel.Map!.OpenSystem).Calls.Count;

    // When
    DoubleClickAt(window, canvas, ordersCenter);

    // Then
    ComponentLevelViewModel level = Assert.IsType<ComponentLevelViewModel>(canvas.Level);
    Assert.Equal(OrdersId, level.ComponentId);
    Assert.Equal(new[] { "api" }, canvas.LaidOutBoxes.Keys);
    Assert.Equal(pendingChangesBefore, ((FakeOpenSystem)viewModel.Map!.OpenSystem).Calls.Count);
  }

  [AvaloniaFact]
  public void DoubleClickingARegion_OpensIt()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    ItemId domainId = ItemId.Parse("domain");
    openSystem.AddRegion(domainId, "Domain", null, RegionShape.Circle, false, null, null, null, CodeScopeRef.ForSystem(), null);
    CodeBoxDto orders = RegionBoxes.Box(CodeOwnerRef.ForComponent(OrdersId), "Orders");
    openSystem.AnswerCodeMap(request => request.Scope.Box is null ? RegionBoxes.Map(RegionBoxes.Circle("domain", orders)) : RegionBoxes.Map(orders));
    viewModel.Map.Level.Refresh();
    Dispatcher.UIThread.RunJobs();
    MapCanvas canvas = CanvasOf(window);
    Rect domain = canvas.LaidOutBoxes[RegionBoxes.KeyOf("domain")];
    Point belowItsNode = new Point(domain.Center.X, domain.Bottom - 20);

    // When
    DoubleClickAt(window, canvas, canvas.Viewport.ToScreenPoint(belowItsNode));

    // Then
    RegionLevelViewModel level = Assert.IsType<RegionLevelViewModel>(canvas.Level);
    Assert.Equal(domainId, level.RegionId);
    Assert.Equal(new[] { MapBoxViewModel.KeyOf(orders.Ref) }, canvas.LaidOutBoxes.Keys);
  }

  [AvaloniaFact]
  public void RightClickAComponent_Open_ShowsItsLevel()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithOrdersAndItsApi(window, viewModel, dialogs);
    MapCanvas canvas = CanvasOf(window);
    Point ordersCenter = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[OrdersId.Value].Center);

    // When
    RightClickAt(window, canvas, ordersCenter);
    List<MenuItem> menuItems = canvas.BoxMenu!.GetRealizedContainers().OfType<MenuItem>().ToList();
    List<object?> headers = menuItems.Select(item => item.Header).ToList();
    MenuItem open = menuItems.Single(item => Equals(item.Header, MapText.Open));
    open.Command!.Execute(open.CommandParameter);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(new object?[] { MapText.Open, MapText.OpenInNewTab, MapText.SplitToNewWindow, MapText.EditComponent, MapText.RenameComponent, MapText.Hide, MapText.ShowConnectionsTo, MapText.ShowConnectionsFrom, MapText.RemoveComponent, MapText.MoveToRegion }, headers);
    ComponentLevelViewModel level = Assert.IsType<ComponentLevelViewModel>(canvas.Level);
    Assert.Equal(OrdersId, level.ComponentId);
  }

  [AvaloniaFact]
  public void DoubleClickBuildUnit_ShowsItsNamespaces()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithOrdersAndItsApi(window, viewModel, dialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    openSystem.ScriptCodeMap(ApiScope, new CodeMapDto(new[] { NodeBox("N:Shop", "Shop", "«namespace»", CodeNodeKind.Namespace) }, Array.Empty<CodeLineDto>(), ApiPath));
    viewModel.Map.OpenComponent(OrdersId);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    MapCanvas canvas = CanvasOf(window);
    Point apiCenter = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes["api"].Center);

    // When
    DoubleClickAt(window, canvas, apiCenter);

    // Then
    CodeLevelViewModel level = Assert.IsType<CodeLevelViewModel>(canvas.Level);
    Assert.Equal(ApiScope, level.Scope);
    string shopKey = MapBoxViewModel.KeyOf(CodeBoxRef.ForNode(Api, CodeKey.Parse("N:Shop")));
    Assert.Equal(new[] { shopKey }, canvas.LaidOutBoxes.Keys);
    Assert.Equal("«namespace»", canvas.KindLabelOf(shopKey));
  }

  [AvaloniaFact]
  public void DoubleClickType_ShowsMembersWithKindLabels()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithOrdersAndItsApi(window, viewModel, dialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    CodeBoxRef order = CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Shop.Order"));
    CodeScopeRef orderScope = CodeScopeRef.ForBox(order);
    openSystem.ScriptCodeMap(ApiScope, new CodeMapDto(new[] { NodeBox("T:Shop.Order", "Order", "«record»", CodeNodeKind.Type) }, Array.Empty<CodeLineDto>(), ApiPath));
    CodeCrumbDto[] orderPath = { ApiPath[0], new CodeCrumbDto("Order", orderScope) };
    openSystem.ScriptCodeMap(orderScope, new CodeMapDto(new[] { NodeBox("P:Shop.Order.Total", "Total", "«property»", CodeNodeKind.Member) }, Array.Empty<CodeLineDto>(), orderPath));
    viewModel.Map.OpenCode(ApiScope);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    MapCanvas canvas = CanvasOf(window);
    string orderKey = MapBoxViewModel.KeyOf(order);
    Point orderCenter = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[orderKey].Center);

    // When
    DoubleClickAt(window, canvas, orderCenter);

    // Then
    string totalKey = MapBoxViewModel.KeyOf(CodeBoxRef.ForNode(Api, CodeKey.Parse("P:Shop.Order.Total")));
    Assert.Equal(orderScope, Assert.IsType<CodeLevelViewModel>(canvas.Level).Scope);
    Assert.Equal("«property»", canvas.KindLabelOf(totalKey));
    Assert.Equal(BoxShape.Member, canvas.ShapeOf(totalKey));
  }

  [AvaloniaFact]
  public void BreadcrumbClick_GoesBackUp()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithOrdersAndItsApi(window, viewModel, dialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    openSystem.ScriptCodeMap(ApiScope, new CodeMapDto(Array.Empty<CodeBoxDto>(), Array.Empty<CodeLineDto>(), ApiPath));
    viewModel.Map.OpenCode(ApiScope);
    Dispatcher.UIThread.RunJobs();
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    ItemsControl breadcrumbs = mapView.FindControl<ItemsControl>(SystemMapView.BreadcrumbsName)!;
    List<Button> buttons = breadcrumbs.GetVisualDescendants().OfType<Button>().ToList();
    List<object?> crumbsShown = buttons.Select(button => button.Content).ToList();

    // When
    Button component = buttons.Single(button => Equals(button.Content, "Orders"));
    component.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(new object?[] { MapText.World, "Shop", "Orders", "Orders API" }, crumbsShown);
    Assert.IsType<ComponentLevelViewModel>(CanvasOf(window).Level);
  }

  private static CodeBoxDto NodeBox(string key, string name, string kindLabel, CodeNodeKind kind)
  {
    CodeBoxRef box = CodeBoxRef.ForNode(Api, CodeKey.Parse(key));
    bool canExpand = kind != CodeNodeKind.Member;
    return new CodeBoxDto(box, name, kindLabel, kind, CodeOwnership.Viewed, canExpand, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
  }

  private static void DoubleClickAt(MainWindow window, MapCanvas canvas, Point canvasPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Left);
    window.MouseUp(windowPoint, MouseButton.Left);
    window.MouseDown(windowPoint, MouseButton.Left);
    window.MouseUp(windowPoint, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }

  private static void RightClickAt(MainWindow window, MapCanvas canvas, Point canvasPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Right);
    window.MouseUp(windowPoint, MouseButton.Right);
    Dispatcher.UIThread.RunJobs();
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

  private static void StartSystemWithOrdersAndItsApi(
    MainWindow window,
    MainWindowViewModel viewModel,
    ScriptedDialogService dialogs)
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

    IOpenSystem openSystem = viewModel.Map!.OpenSystem;
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }
}
