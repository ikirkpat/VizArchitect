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
  [AvaloniaFact]
  public async Task HideButton_ShowsEdgeStrip_ClickStripBringsPanelBack()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem) = NewShopWithApi();
    MainWindow window = await OpenShop(viewModel);
    Settle(window, () => openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId)));
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    PlanChangesPanel panel = mapView.FindControl<PlanChangesPanel>(SystemMapView.PlanChangesName)!;
    double shownWidth = panel.Bounds.Width;
    Button hide = panel.FindControl<Button>(PlanChangesPanel.HideButtonName)!;
    Button strip = panel.FindControl<Button>(PlanChangesPanel.ShowStripName)!;

    // When
    ClickCenter(window, hide);
    double hiddenWidth = panel.Bounds.Width;
    bool isTreeVisibleWhileHidden = panel.FindControl<TreeView>(PlanChangesPanel.ChangeTreeName)!.IsEffectivelyVisible;
    bool isStripVisibleWhileHidden = strip.IsEffectivelyVisible;
    ClickCenter(window, strip);

    // Then
    Assert.Equal(PlanChangesViewModel.HiddenStripWidth, hiddenWidth);
    Assert.False(isTreeVisibleWhileHidden);
    Assert.True(isStripVisibleWhileHidden);
    Assert.Equal(shownWidth, panel.Bounds.Width);
    Assert.True(panel.FindControl<TreeView>(PlanChangesPanel.ChangeTreeName)!.IsEffectivelyVisible);
    Assert.False(strip.IsEffectivelyVisible);
    Assert.Equal(MapText.HidePlanChanges, ToolTip.GetTip(hide));
    Assert.Equal(MapText.ShowPlanChanges, ToolTip.GetTip(strip));
  }

  private static void ClickCenter(MainWindow window, Control control)
  {
    Point center = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;
    window.MouseDown(center, MouseButton.Left);
    window.MouseUp(center, MouseButton.Left);
    Settle(window, () => { });
  }

  [AvaloniaFact]
  public async Task CtrlShiftClickChange_OpensNewWindow()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem) = NewShopWithApi();
    MainWindow window = await OpenShop(viewModel);
    Settle(window, () => openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId)));
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    PlanChangesPanel panel = mapView.FindControl<PlanChangesPanel>(SystemMapView.PlanChangesName)!;
    Button apiEntry = JumpButtonNamed(panel, "Orders API");
    Point center = apiEntry.TranslatePoint(new Point(apiEntry.Bounds.Width / 2, apiEntry.Bounds.Height / 2), window)!.Value;

    // When
    window.MouseDown(center, MouseButton.Left, RawInputModifiers.Control | RawInputModifiers.Shift);
    window.MouseUp(center, MouseButton.Left, RawInputModifiers.Control | RawInputModifiers.Shift);
    Settle(window, () => { });

    // Then
    MainWindow opened = Assert.Single(window.OpenedWindows);
    ComponentLevelViewModel level = Assert.IsType<ComponentLevelViewModel>(((MainWindowViewModel)opened.DataContext!).Map!.Level);
    Assert.Equal(ApiId.Value, level.Selection.SingleBox?.Key);
    Assert.Single(viewModel.Map!.Tabs.Tabs);
  }

  [AvaloniaFact]
  public async Task CtrlClickChange_OpensNewTab()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem) = NewShopWithApi();
    MainWindow window = await OpenShop(viewModel);
    Settle(window, () => openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId)));
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    PlanChangesPanel panel = mapView.FindControl<PlanChangesPanel>(SystemMapView.PlanChangesName)!;
    Button apiEntry = JumpButtonNamed(panel, "Orders API");
    Point center = apiEntry.TranslatePoint(new Point(apiEntry.Bounds.Width / 2, apiEntry.Bounds.Height / 2), window)!.Value;

    // When
    window.MouseDown(center, MouseButton.Left, RawInputModifiers.Control);
    window.MouseUp(center, MouseButton.Left, RawInputModifiers.Control);
    Settle(window, () => { });

    // Then
    MapTabsViewModel tabs = viewModel.Map!.Tabs;
    Assert.Equal(2, tabs.Tabs.Count);
    Assert.Same(tabs.Tabs[1], tabs.Active);
    ComponentLevelViewModel level = Assert.IsType<ComponentLevelViewModel>(viewModel.Map.Level);
    Assert.Equal(ApiId.Value, level.Selection.SingleBox?.Key);
  }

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
    Settle(window, () => openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId)));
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
    Settle(window, () => openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId)));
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
    Settle(window, () => openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId)));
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

  [AvaloniaFact]
  public async Task OpenPlan_ATypeChange_StartsCollapsedAndOpensByHand()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem) = NewShopWithApi();
    openSystem.PlanChanges = new[] { SystemChange(CartFileChange()) };
    MainWindow window = await OpenShop(viewModel);
    Settle(window, () => openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId)));
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    PlanChangesPanel panel = mapView.FindControl<PlanChangesPanel>(SystemMapView.PlanChangesName)!;
    TreeViewItem file = EntryNamed(panel, "Cart.cs");
    TreeViewItem cart = EntryNamed(panel, "Cart");
    bool wasCartExpanded = cart.IsExpanded;

    // When
    Settle(window, () => cart.IsExpanded = true);

    // Then
    Assert.True(file.IsExpanded);
    Assert.False(wasCartExpanded);
    Assert.True(((PlanChangeItemViewModel)cart.DataContext!).IsExpanded);
  }

  private static TreeViewItem EntryNamed(PlanChangesPanel panel, string name)
  {
    return panel.GetVisualDescendants()
      .OfType<TreeViewItem>()
      .Single(entry => ((PlanChangeItemViewModel)entry.DataContext!).Name == name);
  }

  private static PlanChangeDto CartFileChange()
  {
    PlanStatusDto isNew = new PlanStatusDto(new[] { PlanStatus.New }, null);
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(OrdersId, ApiId);
    CodeBoxRef payBox = CodeBoxRef.ForNode(api, CodeKey.Parse("M:Shop.Cart.Pay"));
    CodeBoxRef cartBox = CodeBoxRef.ForNode(api, CodeKey.Parse("T:Shop.Cart"));
    CodeBoxRef fileBox = CodeBoxRef.ForNode(api, CodeKey.Parse("file:Cart.cs"));
    PlanChangeDto pay = new PlanChangeDto(
      PlanItemRef.ForBox(ItemKind.Member, payBox), "Pay", "«method»", isNew, null, null, payBox, Array.Empty<PlanChangeDto>());
    PlanChangeDto cart = new PlanChangeDto(
      PlanItemRef.ForBox(ItemKind.Type, cartBox), "Cart", "«class»", isNew, null, null, cartBox, new[] { pay });
    return new PlanChangeDto(
      PlanItemRef.ForBox(ItemKind.CodeFile, fileBox), "Cart.cs", "«file»", isNew, null, null, fileBox, new[] { cart });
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
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(PlanId), null));
    openSystem.PlanChanges = new[] { SystemChange() };

    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutSystem(folderPath, openSystem);
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerSystemFileToOpen(folderPath);
    MainWindowViewModel viewModel = new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
    return (viewModel, openSystem);
  }

  private static (MainWindowViewModel ViewModel, FakeOpenSystem OpenSystem) NewShopWithOrdersRenamed()
  {
    string folderPath = Path.GetFullPath("/systems/shop");
    PlanStatusDto renamed = new PlanStatusDto(new[] { PlanStatus.Renamed }, null);
    ComponentDto orders = new ComponentDto(OrdersId, "Orders", null, Array.Empty<BuildUnitDto>(), renamed);
    SystemDto shop = FakeOpenSystem.NewSystem().Current with { Components = new[] { orders } };
    FakeOpenSystem openSystem = new FakeOpenSystem(shop, folderPath, false);
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(PlanId), null));
    openSystem.PlanChanges = new[]
    {
      new PlanChangeDto(PlanItemRef.ForComponent(OrdersId), "Orders", "«component»", renamed, "renamed from Sales", null, null, Array.Empty<PlanChangeDto>()),
    };

    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutSystem(folderPath, openSystem);
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerSystemFileToOpen(folderPath);
    MainWindowViewModel viewModel = new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
    return (viewModel, openSystem);
  }

  private static void RightClickAt(MainWindow window, MapCanvas canvas, Point canvasPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Right);
    window.MouseUp(windowPoint, MouseButton.Right);
    Dispatcher.UIThread.RunJobs();
  }

  private static PlanChangeDto SystemChange(params PlanChangeDto[] apiChildren)
  {
    PlanStatusDto isNew = new PlanStatusDto(new[] { PlanStatus.New }, null);
    PlanStatusDto isModified = new PlanStatusDto(new[] { PlanStatus.Modified }, null);
    PlanChangeDto api = new PlanChangeDto(
      PlanItemRef.ForBuildUnit(OrdersId, ApiId), "Orders API", "«build unit»", isNew, null, CodeScopeRef.ForComponent(OrdersId), null, apiChildren);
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
