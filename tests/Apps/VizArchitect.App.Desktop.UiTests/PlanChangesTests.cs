using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class PlanChangesTests
{
  private static readonly ItemId ShopId = ItemId.Parse("shop");
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");

  [AvaloniaFact]
  public async Task OpenPlan_ClickAChange_ShowsItsLevelWithItSelected()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem) = NewShopWithApi();
    MainWindow window = await OpenShop(viewModel);
    Settle(window, () => openSystem.OpenPlan(PlanId));
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    PlanChangesPanel panel = mapView.FindControl<PlanChangesPanel>(SystemMapView.PlanChangesName)!;
    Button apiEntry = JumpButtonNamed(panel, "Orders API");

    // When
    Settle(window, () => apiEntry.Command!.Execute(null));

    // Then
    Assert.True(panel.IsVisible);
    Assert.Equal("Add payments", panel.FindControl<TextBlock>(PlanChangesPanel.PlanTitleName)!.Text);
    ComponentLevelViewModel level = Assert.IsType<ComponentLevelViewModel>(viewModel.Map!.Level);
    Assert.Equal(OrdersId, level.ComponentId);
    Assert.Equal(ApiId.Value, level.Selection.SingleBox?.Key);
  }

  [AvaloniaFact]
  public async Task RevertChange_FromABoxMenu_RevertsIt()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem) = NewShopWithOrdersRenamed();
    MainWindow window = await OpenShop(viewModel);
    Settle(window, () => openSystem.OpenPlan(PlanId));
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    MapCanvas canvas = mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
    Point center = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[OrdersId.Value].Center);
    RightClickAt(window, canvas, center);
    MenuItem revert = canvas.BoxMenu!.GetRealizedContainers().OfType<MenuItem>().Single(item => Equals(item.Header, MapText.RevertChange));

    // When
    Settle(window, () => revert.Command!.Execute(revert.CommandParameter));

    // Then
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.RevertPlanItem), write.Method);
    Assert.Equal(new object?[] { PlanItemRef.ForComponent(OrdersId) }, write.Arguments);
  }

  [AvaloniaFact]
  public async Task DragTheRightEdge_WidensTheChangeList()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem) = NewShopWithApi();
    MainWindow window = await OpenShop(viewModel);
    Settle(window, () => openSystem.OpenPlan(PlanId));
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    PlanChangesPanel panel = mapView.FindControl<PlanChangesPanel>(SystemMapView.PlanChangesName)!;
    Border grip = panel.FindControl<Border>(PlanChangesPanel.ResizeGripName)!;
    double widthBefore = panel.Bounds.Width;
    Point start = grip.TranslatePoint(grip.Bounds.Center - grip.Bounds.Position, window)!.Value;
    Point end = start + new Point(100, 0);

    // When
    window.MouseDown(start, MouseButton.Left);
    window.MouseMove(end, RawInputModifiers.LeftMouseButton);
    window.MouseUp(end, MouseButton.Left);
    Settle(window, () => { });

    // Then
    Assert.Equal(widthBefore + 100, panel.Bounds.Width);
  }

  private static Button JumpButtonNamed(PlanChangesPanel panel, string name)
  {
    return panel.GetVisualDescendants()
      .OfType<Button>()
      .Where(button => button.Name == PlanChangesPanel.JumpButtonName)
      .Single(button => ((PlanChangeItemViewModel)button.DataContext!).Name == name);
  }

  private static (MainWindowViewModel ViewModel, FakeOpenSystem OpenSystem) NewShopWithApi()
  {
    string folderPath = Path.GetFullPath("/systems/shop");
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, folderPath, false);
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.AddBuildUnit(OrdersId, ApiId, "Orders API", null, null, null);
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch));
    openSystem.PlanChanges = new[] { SystemChange() };

    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutSystem(folderPath, openSystem);
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerSystemFileToOpen(folderPath);
    MainWindowViewModel viewModel = new MainWindowViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner());
    return (viewModel, openSystem);
  }

  private static (MainWindowViewModel ViewModel, FakeOpenSystem OpenSystem) NewShopWithOrdersRenamed()
  {
    string folderPath = Path.GetFullPath("/systems/shop");
    PlanStatusDto renamed = new PlanStatusDto(new[] { PlanStatus.Renamed }, null);
    ComponentDto orders = new ComponentDto(OrdersId, "Orders", null, Array.Empty<BuildUnitDto>(), renamed);
    SystemDto shop = FakeOpenSystem.NewSystem().Current with { Components = new[] { orders } };
    FakeOpenSystem openSystem = new FakeOpenSystem(shop, folderPath, false);
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch));
    openSystem.PlanChanges = new[]
    {
      new PlanChangeDto(PlanItemRef.ForComponent(OrdersId), "Orders", "«component»", renamed, "renamed from Sales", null, null, Array.Empty<PlanChangeDto>()),
    };

    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutSystem(folderPath, openSystem);
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerSystemFileToOpen(folderPath);
    MainWindowViewModel viewModel = new MainWindowViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner());
    return (viewModel, openSystem);
  }

  private static void RightClickAt(MainWindow window, MapCanvas canvas, Point canvasPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Right);
    window.MouseUp(windowPoint, MouseButton.Right);
    Dispatcher.UIThread.RunJobs();
  }

  private static PlanChangeDto SystemChange()
  {
    PlanStatusDto isNew = new PlanStatusDto(new[] { PlanStatus.New }, null);
    PlanStatusDto isModified = new PlanStatusDto(new[] { PlanStatus.Modified }, null);
    PlanChangeDto api = new PlanChangeDto(
      PlanItemRef.ForBuildUnit(OrdersId, ApiId), "Orders API", "«build unit»", isNew, null, CodeScopeRef.ForComponent(OrdersId), null, Array.Empty<PlanChangeDto>());
    PlanChangeDto orders = new PlanChangeDto(
      PlanItemRef.ForComponent(OrdersId), "Orders", "«component»", isModified, null, null, null, new[] { api });
    return new PlanChangeDto(PlanItemRef.ForSystem(ShopId), "Shop", "«system»", isModified, null, null, null, new[] { orders });
  }

  private static async Task<MainWindow> OpenShop(MainWindowViewModel viewModel)
  {
    MainWindow window = new MainWindow(viewModel);
    window.Show();

    IAsyncRelayCommand openSystem = (IAsyncRelayCommand)window.FindControl<MenuItem>(MainWindow.OpenSystemMenuItemName)!.Command!;
    await openSystem.ExecuteAsync(null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    return window;
  }

  private static void Settle(MainWindow window, Action act)
  {
    act();
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }
}
