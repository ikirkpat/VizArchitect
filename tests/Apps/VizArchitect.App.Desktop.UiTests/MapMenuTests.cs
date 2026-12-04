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
using VizArchitect.App.Desktop.Views;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class MapMenuTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");

  [AvaloniaFact]
  public void RightClickEmptySpace_AddComponent_PutsTheBoxWhereYouClicked()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    MainWindowViewModel viewModel = new MainWindowViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner());
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystem(window, dialogs);
    MapCanvas canvas = CanvasOf(window);
    string newComponentId = "billing";
    dialogs.AnswerDialog(dialogViewModel =>
    {
      ComponentDialogViewModel dialog = (ComponentDialogViewModel)dialogViewModel;
      dialog.IdText = newComponentId;
      dialog.Name = "Billing";
      return dialog.Confirm();
    });
    Point rightClickSpot = new Point(300, 200);

    // When
    RightClickAt(window, canvas, rightClickSpot);
    ContextMenu menu = canvas.MapMenu!;
    bool isMenuOpen = menu.IsOpen;
    List<MenuItem> menuItems = menu.GetRealizedContainers().OfType<MenuItem>().ToList();
    MenuItem addComponent = Assert.Single(menuItems);
    addComponent.Command!.Execute(addComponent.CommandParameter);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.True(isMenuOpen);
    Assert.Equal(MapText.AddComponent, addComponent.Header);
    Assert.Null(viewModel.Map!.Level.Selection.SingleBox);
    Point expectedTopLeft = canvas.Viewport.ToMapPoint(rightClickSpot);
    Assert.Equal(expectedTopLeft, canvas.LaidOutBoxes[newComponentId].TopLeft);
  }

  [AvaloniaFact]
  public void ButtonRow_HasEditSystemAndRefreshAllCode()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    MainWindowViewModel viewModel = new MainWindowViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner());
    MainWindow window = new MainWindow(viewModel);
    window.Show();

    // When
    StartSystem(window, dialogs);

    // Then
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    ItemsControl breadcrumbs = mapView.FindControl<ItemsControl>(SystemMapView.BreadcrumbsName)!;
    Visual breadcrumbBar = breadcrumbs.GetVisualParent()!;

    List<string?> buttonNames = mapView
      .GetVisualDescendants()
      .OfType<Button>()
      .Where(button => !button.GetVisualAncestors().Contains(breadcrumbBar))
      .Where(button => button.IsEffectivelyVisible)
      .Select(button => button.Name)
      .ToList();

    Assert.Equal(new[] { SystemMapView.EditSystemDetailsButtonName, SystemMapView.RefreshAllCodeButtonName }, buttonNames);
  }

  [AvaloniaFact]
  public void RightClickType_ShowsOpenInEditorWithItsShortcut()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = new MainWindowViewModel(new FakeSystemSessions(), dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner());
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystem(window, dialogs);
    ItemId ordersId = ItemId.Parse("orders");
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(ordersId, ItemId.Parse("api"));
    CodeScopeRef apiScope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(api));
    CodeSpotDto spot = new CodeSpotDto(Path.GetFullPath("/code/shop/src/Order.cs"), CodePath.Parse("src/Order.cs"), 12, null);
    CodeBoxRef orderRef = CodeBoxRef.ForNode(api, CodeKey.Parse("T:Shop.Order"));
    CodeBoxDto order = new CodeBoxDto(orderRef, "Order", "«class»", CodeNodeKind.Type, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false, Spot: spot);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    openSystem.AddComponent(ordersId, "Orders", null);
    openSystem.AddBuildUnit(ordersId, ItemId.Parse("api"), "Orders API", null, null, null);
    openSystem.ScriptCodeMap(apiScope, new CodeMapDto(new[] { order }, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>()));
    viewModel.Map.OpenCode(apiScope);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    MapCanvas canvas = CanvasOf(window);
    Rect orderBox = canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(orderRef)];
    Point orderSpot = canvas.Viewport.ToScreenPoint(orderBox.Center);

    // When
    RightClickAt(window, canvas, orderSpot);
    List<MenuItem> menuItems = canvas.BoxMenu!.GetRealizedContainers().OfType<MenuItem>().ToList();

    // Then
    MenuItem openInEditor = Assert.Single(menuItems, item => Equals(item.Header, MapText.OpenInEditor));
    KeyModifiers commandModifiers = PlatformKeys.CommandModifiers();
    Assert.Equal(new KeyGesture(Key.G, commandModifiers), openInEditor.InputGesture);
  }

  [AvaloniaFact]
  public void RightClickOnACodeLevelsEmptySpace_OpensNoMenu()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = new MainWindowViewModel(new FakeSystemSessions(), dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner());
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystem(window, dialogs);
    ShowApiLevel(window, viewModel);
    MapCanvas canvas = CanvasOf(window);
    Point emptySpace = new Point(canvas.Bounds.Width - 20, canvas.Bounds.Height - 20);

    // When
    RightClickAt(window, canvas, emptySpace);

    // Then
    Assert.False(canvas.MapMenu!.IsOpen);
  }

  [AvaloniaFact]
  public void RightClickOnASelectedBox_KeepsTheSelection()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = new MainWindowViewModel(new FakeSystemSessions(), dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner());
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystem(window, dialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.AddComponent(ItemId.Parse("billing"), "Billing", null);
    window.UpdateLayout();
    MapCanvas canvas = CanvasOf(window);
    Point ordersCenter = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes["orders"].Center);
    Point billingCenter = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes["billing"].Center);
    ClickAt(window, canvas, ordersCenter, RawInputModifiers.None);
    ClickAt(window, canvas, billingCenter, RawInputModifiers.Control);

    // When
    RightClickAt(window, canvas, ordersCenter);

    // Then
    Assert.Equal(2, canvas.Level!.Selection.ShownBoxes().Count);
  }

  private static MapCanvas CanvasOf(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }

  private static void RightClickAt(MainWindow window, MapCanvas canvas, Point canvasPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Right);
    window.MouseUp(windowPoint, MouseButton.Right);
    Dispatcher.UIThread.RunJobs();
  }

  private static void ClickAt(MainWindow window, MapCanvas canvas, Point canvasPoint, RawInputModifiers modifiers)
  {
    Point windowPoint = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Left, modifiers);
    window.MouseUp(windowPoint, MouseButton.Left, modifiers);
    Dispatcher.UIThread.RunJobs();
  }

  // Shows the Orders API build unit's level, holding one closed type.
  private static void ShowApiLevel(MainWindow window, MainWindowViewModel viewModel)
  {
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("api"));
    CodeScopeRef apiScope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(api));
    CodeBoxRef order = CodeBoxRef.ForNode(api, CodeKey.Parse("T:Shop.Order"));
    CodeBoxDto orderBox = new CodeBoxDto(order, "Order", "«class»", CodeNodeKind.Type, CodeOwnership.Viewed, false, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    CodeMapDto map = new CodeMapDto(new[] { orderBox }, Array.Empty<CodeLineDto>(), new[] { new CodeCrumbDto("Orders API", apiScope) });

    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    openSystem.ScriptCodeMap(apiScope, map);
    viewModel.Map.OpenCode(apiScope);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }

  private static void StartSystem(MainWindow window, ScriptedDialogService dialogs)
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
    window.UpdateLayout();
  }
}
