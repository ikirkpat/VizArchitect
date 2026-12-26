using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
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
    TreeView changeTree = panel.FindControl<TreeView>(PlanChangesPanel.ChangeTreeName)!;
    Assert.True(changeTree.IsEffectivelyVisible);
    Assert.False(strip.IsEffectivelyVisible);
    Assert.Equal(MapText.HidePlanChanges, ToolTip.GetTip(hide));
    Assert.Equal(MapText.ShowPlanChanges, ToolTip.GetTip(strip));
  }

  private static void ClickCenter(MainWindow window, Control control)
  {
    Point center = MapWindowDriver.CenterOf(control, window);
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
    Point center = MapWindowDriver.CenterOf(apiEntry, window);

    RawInputModifiers newWindowKeys = RawInputModifiers.Control | RawInputModifiers.Shift;

    // When
    window.MouseDown(center, MouseButton.Left, newWindowKeys);
    window.MouseUp(center, MouseButton.Left, newWindowKeys);
    Settle(window, () => { });

    // Then
    MainWindow opened = Assert.Single(window.OpenedWindows);
    MainWindowViewModel openedViewModel = (MainWindowViewModel)opened.DataContext!;
    ComponentLevelViewModel level = Assert.IsType<ComponentLevelViewModel>(openedViewModel.Map!.Level);
    string? selectedKey = level.Selection.SingleBox?.Key;
    Assert.Equal(ApiId.Value, selectedKey);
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
    Point center = MapWindowDriver.CenterOf(apiEntry, window);

    // When
    window.MouseDown(center, MouseButton.Left, RawInputModifiers.Control);
    window.MouseUp(center, MouseButton.Left, RawInputModifiers.Control);
    Settle(window, () => { });

    // Then
    MapTabsViewModel tabs = viewModel.Map!.Tabs;
    Assert.Equal(2, tabs.Tabs.Count);
    Assert.Same(tabs.Tabs[1], tabs.Active);
    ComponentLevelViewModel level = Assert.IsType<ComponentLevelViewModel>(viewModel.Map.Level);
    string? selectedKey = level.Selection.SingleBox?.Key;
    Assert.Equal(ApiId.Value, selectedKey);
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
  public async Task RevertChange_OnARegion_PutsItBack()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem) = NewShopWithApi();
    MainWindow window = await OpenShop(viewModel);
    PlanStatusDto modified = new PlanStatusDto(new[] { PlanStatus.Modified }, null);
    CodeBoxDto domain = RegionBoxes.Circle("domain") with { PlanStatus = modified };
    openSystem.ScriptCodeMap(CodeScopeRef.ForSystem(), RegionBoxes.Map(domain));
    Settle(window, () => openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId)));
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    MapCanvas canvas = mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
    Point name = canvas.Viewport.ToScreenPoint(canvas.RegionNameSpotOf(RegionBoxes.KeyOf("domain"))!.Value.Center);
    RightClickAt(window, canvas, name);
    MenuItem revert = canvas.BoxMenu!.GetRealizedContainers().OfType<MenuItem>().Single(item => Equals(item.Header, MapText.RevertChange));

    // When
    Settle(window, () => revert.Command!.Execute(revert.CommandParameter));

    // Then
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.RevertPlanItem), write.Method);
    Assert.Equal(new object?[] { PlanItemRef.ForRegion(ItemId.Parse("domain")) }, write.Arguments);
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

  [AvaloniaFact]
  public async Task ModeChoice_SwitchesAndMarksCurrent()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem) = NewShopWithApi(new FakeMachineSettings());
    MainWindow window = await OpenShop(viewModel);
    Settle(window, () => openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId)));
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    PlanChangesPanel panel = mapView.FindControl<PlanChangesPanel>(SystemMapView.PlanChangesName)!;
    ToggleButton structured = panel.FindControl<ToggleButton>(PlanChangesPanel.StructuredModeButtonName)!;
    ToggleButton compact = panel.FindControl<ToggleButton>(PlanChangesPanel.CompactModeButtonName)!;
    ToggleButton minimal = panel.FindControl<ToggleButton>(PlanChangesPanel.MinimalModeButtonName)!;
    bool wasMinimalMarked = minimal.IsChecked == true;
    bool wasStructuredMarked = structured.IsChecked == true;

    // When
    ClickCenter(window, structured);
    ClickCenter(window, structured);

    // Then
    Assert.True(wasMinimalMarked);
    Assert.False(wasStructuredMarked);
    Assert.True(structured.IsChecked);
    Assert.False(compact.IsChecked);
    Assert.False(minimal.IsChecked);
    Assert.Equal(MapText.ChangeListStructured, structured.Content);
    TreeView changeTree = panel.FindControl<TreeView>(PlanChangesPanel.ChangeTreeName)!;
    PlanChangeItemViewModel top = Assert.Single(changeTree.Items.Cast<PlanChangeItemViewModel>());
    Assert.Equal("Shop", top.Name);
  }

  [AvaloniaFact]
  public async Task Compact_ShowsFoldedLineWithPath()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem) = NewShopWithApi();
    openSystem.PlanChanges = new[] { SystemChange(InvoiceTwoNamespacesDeep()) };
    MainWindow window = await OpenShop(viewModel);
    Settle(window, () => openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId)));
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    PlanChangesPanel panel = mapView.FindControl<PlanChangesPanel>(SystemMapView.PlanChangesName)!;
    ToggleButton compact = panel.FindControl<ToggleButton>(PlanChangesPanel.CompactModeButtonName)!;

    // When
    ClickCenter(window, compact);

    // Then
    TreeViewItem invoice = EntryNamed(panel, "Invoice");
    IEnumerable<TextBlock> invoiceTexts = invoice.GetVisualDescendants().OfType<TextBlock>();
    IEnumerable<TreeViewItem> entries = panel.GetVisualDescendants().OfType<TreeViewItem>();

    Assert.Contains(
      invoiceTexts,
      text => text.Text == "(Orders API#Shop/Orders/)" && text.IsEffectivelyVisible);

    Assert.DoesNotContain(
      entries,
      entry => IsFoldedAway((PlanChangeItemViewModel)entry.DataContext!));
  }

  [AvaloniaFact]
  public async Task Minimal_ShowsFlatLinesWithoutArrows()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem) = NewShopWithApi(new FakeMachineSettings());
    openSystem.PlanChanges = new[] { SystemChange(InvoiceTwoNamespacesDeep()) };
    MainWindow window = await OpenShop(viewModel);

    // When
    Settle(window, () => openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId)));

    // Then
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    PlanChangesPanel panel = mapView.FindControl<PlanChangesPanel>(SystemMapView.PlanChangesName)!;
    IEnumerable<TreeViewItem> entries = panel.GetVisualDescendants().OfType<TreeViewItem>();
    TreeViewItem invoice = Assert.Single(entries);
    PlanChangeItemViewModel invoiceLine = (PlanChangeItemViewModel)invoice.DataContext!;
    IEnumerable<TextBlock> invoiceTexts = invoice.GetVisualDescendants().OfType<TextBlock>();
    Assert.Equal("Invoice", invoiceLine.Name);
    Assert.Equal(0, invoice.ItemCount);

    Assert.Contains(
      invoiceTexts,
      text => text.Text == "(Orders/Orders API#Shop/Orders/)" && text.IsEffectivelyVisible);
  }

  // The entries a Compact list folds into Invoice's line: Orders API and the Shop namespace (not
  // the system, also named Shop).
  private static bool IsFoldedAway(PlanChangeItemViewModel line)
  {
    return line.Name == "Orders API" || (line.Name == "Shop" && line.KindLabel == "«namespace»");
  }

  // A new class, Shop.Orders.Invoice, in Orders API: two namespaces deep, neither changed itself.
  private static PlanChangeDto InvoiceTwoNamespacesDeep()
  {
    PlanStatusDto isNew = new PlanStatusDto(new[] { PlanStatus.New }, null);
    PlanStatusDto isModified = new PlanStatusDto(new[] { PlanStatus.Modified }, null);
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(OrdersId, ApiId);
    CodeBoxRef invoiceBox = CodeBoxRef.ForNode(api, CodeKey.Parse("T:Shop.Orders.Invoice"));
    CodeBoxRef ordersBox = CodeBoxRef.ForNode(api, CodeKey.Parse("N:Shop.Orders"));
    CodeBoxRef shopBox = CodeBoxRef.ForNode(api, CodeKey.Parse("N:Shop"));
    PlanItemRef invoiceItem = PlanItemRef.ForBox(ItemKind.Type, invoiceBox);
    PlanItemRef ordersItem = PlanItemRef.ForBox(ItemKind.Namespace, ordersBox);
    PlanItemRef shopItem = PlanItemRef.ForBox(ItemKind.Namespace, shopBox);
    PlanChangeDto[] none = Array.Empty<PlanChangeDto>();

    PlanChangeDto invoice = new PlanChangeDto(
      invoiceItem,
      "Invoice",
      "«class»",
      isNew,
      null,
      null,
      invoiceBox,
      none,
      null,
      true);

    PlanChangeDto orders = new PlanChangeDto(
      ordersItem,
      "Orders",
      "«namespace»",
      isModified,
      null,
      null,
      ordersBox,
      new[] { invoice });

    return new PlanChangeDto(
      shopItem,
      "Shop",
      "«namespace»",
      isModified,
      null,
      null,
      shopBox,
      new[] { orders });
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

  // The shop, its change list starting in Structured mode.
  private static (MainWindowViewModel ViewModel, FakeOpenSystem OpenSystem) NewShopWithApi()
  {
    FakeMachineSettings structuredSettings = new FakeMachineSettings();
    structuredSettings.Mode = ChangeListViewMode.Structured;
    return NewShopWithApi(structuredSettings);
  }

  private static (MainWindowViewModel ViewModel, FakeOpenSystem OpenSystem) NewShopWithApi(FakeMachineSettings machineSettings)
  {
    string folderPath = Path.GetFullPath("/systems/shop");
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, folderPath, false);
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.AddBuildUnit(OrdersId, ApiId, "Orders API", null, null, null);
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(PlanId), null));
    openSystem.PlanChanges = new[] { SystemChange() };

    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutSystem(folderPath + "/shop.vas", openSystem);
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerSystemOrPlanFileToOpen(folderPath + "/shop.vas");
    MainWindowViewModel viewModel = TestWindows.NewPrimary(dialogs, sessions, machineSettings);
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
    sessions.PutSystem(folderPath + "/shop.vas", openSystem);
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerSystemOrPlanFileToOpen(folderPath + "/shop.vas");
    MainWindowViewModel viewModel = TestWindows.NewPrimary(dialogs, sessions);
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

    IAsyncRelayCommand openSystem = (IAsyncRelayCommand)window.FindControl<MenuItem>(MainWindow.OpenMenuItemName)!.Command!;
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
