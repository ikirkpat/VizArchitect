using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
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

public class ViewMenuTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");

  [AvaloniaFact]
  public void ComponentLevel_SpreadsItsBuildUnitsInRows_ByDefault_WhateverTheirLinks()
  {
    // Given
    MainWindow window = ShowWindow(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs);

    // When
    StartSystemInOrders(window, viewModel, dialogs, new[] { PackageLink("web", "domain"), PackageLink("domain", "data") }, "data", "domain", "web");
    MapCanvas canvas = CanvasOf(window);

    // Then
    Rect data = canvas.LaidOutBoxes["data"];
    Rect domain = canvas.LaidOutBoxes["domain"];
    Rect web = canvas.LaidOutBoxes["web"];
    Assert.Equal(data.Top, domain.Top);
    Assert.True(data.Right < domain.Left);
    Assert.True(data.Bottom < web.Top);
    Assert.Equal(data.Left, web.Left);
  }

  [AvaloniaFact]
  public void ViewMenu_HasFitToViewAndResetLayout()
  {
    // Given
    MainWindow window = ShowWindow(out _, out _);

    // When
    MenuItem fitToView = window.FindControl<MenuItem>(MainWindow.FitToViewMenuItemName)!;
    MenuItem resetLayout = window.FindControl<MenuItem>(MainWindow.ResetLayoutMenuItemName)!;

    // Then
    Assert.Equal(WindowText.FitToView, fitToView.Header);
    Assert.Equal(WindowText.ResetLayout, resetLayout.Header);
    Assert.Equal(WindowText.View, ((MenuItem)fitToView.Parent!).Header);
  }

  [AvaloniaFact]
  public void FitToView_AfterPanningAway_ShowsEveryBox()
  {
    // Given
    MainWindow window = ShowWindow(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs);
    StartSystemInOrders(window, viewModel, dialogs, Array.Empty<IntegrationDto>(), "web", "domain", "data");
    MapCanvas canvas = CanvasOf(window);
    canvas.Viewport.PanBy(new Vector(-5000, -5000));

    // When
    window.FindControl<MenuItem>(MainWindow.FitToViewMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Rect canvasArea = new Rect(canvas.Bounds.Size);
    Assert.All(canvas.LaidOutBoxes.Values, box => Assert.True(canvasArea.Contains(ScreenRectOf(canvas, box)), $"{box} isn't in view"));
  }

  [AvaloniaFact]
  public void ResetLayout_AfterDraggingABox_PutsItBackAndShowsEveryBox()
  {
    // Given
    MainWindow window = ShowWindow(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs);
    StartSystemInOrders(window, viewModel, dialogs, new[] { PackageLink("web", "domain") }, "web", "domain");
    MapCanvas canvas = CanvasOf(window);
    Rect laidOut = canvas.LaidOutBoxes["domain"];
    DragFrom(window, canvas, canvas.Viewport.ToScreenPoint(laidOut.Center), new Vector(300, 200));
    canvas.Viewport.PanBy(new Vector(-5000, 0));
    dialogs.AnswerConfirm(true);

    // When
    window.FindControl<MenuItem>(MainWindow.ResetLayoutMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(laidOut, canvas.LaidOutBoxes["domain"]);
    Rect canvasArea = new Rect(canvas.Bounds.Size);
    Assert.All(canvas.LaidOutBoxes.Values, box => Assert.True(canvasArea.Contains(ScreenRectOf(canvas, box)), $"{box} isn't in view"));
  }

  [AvaloniaFact]
  public void ResetLayout_SaysRegionsAreResetAndResetsThem()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out _);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.Level.OpenSystem;
    CodeScopeRef level = CodeScopeRef.ForSystem();
    openSystem.AnswerCodeMap(request => RegionBoxes.Map(DomainAsSaved(openSystem)));
    openSystem.AddRegion(ItemId.Parse("domain"), "Domain", null, RegionShape.Circle, false, null, null, null, level, null);
    viewModel.Map.Level.RequestResetLayout();
    Dispatcher.UIThread.RunJobs();
    string domain = RegionBoxes.KeyOf("domain");
    Rect laidOut = canvas.LaidOutBoxes[domain];
    openSystem.ArrangeRegions(level, new[] { new RegionPlaceDto(ItemId.Parse("domain"), new RegionArrangementDto(X: 900, Y: 700)) });
    Dispatcher.UIThread.RunJobs();
    Point arrangedCenter = canvas.LaidOutBoxes[domain].Center;
    dialogs.AnswerConfirm(true);

    // When
    window.FindControl<MenuItem>(MainWindow.ResetLayoutMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(new Point(900, 700), arrangedCenter);
    Assert.Equal(new[] { DialogText.ResetLayoutWithRegionsQuestion }, dialogs.ConfirmQuestionsAsked);
    Assert.Empty(openSystem.Current.Regions[0].Levels);
    Assert.Equal(laidOut, canvas.LaidOutBoxes[domain]);
  }

  // The "domain" region, where the system says it's saved on the System level.
  private static CodeBoxDto DomainAsSaved(FakeOpenSystem openSystem)
  {
    RegionArrangementDto arrangement = openSystem.Current.Regions[0].Levels.FirstOrDefault()?.Arrangement ?? new RegionArrangementDto();
    RegionLookDto look = new RegionLookDto(RegionShape.Circle, false, RegionBoxes.Color, arrangement, null, null);
    return RegionBoxes.WithLook("domain", look);
  }

  private static Rect ScreenRectOf(MapCanvas canvas, Rect mapRect)
  {
    Point topLeft = canvas.Viewport.ToScreenPoint(mapRect.TopLeft);
    Point bottomRight = canvas.Viewport.ToScreenPoint(mapRect.BottomRight);
    return new Rect(topLeft, bottomRight);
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

  private static MainWindow ShowWindow(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs)
  {
    dialogs = new ScriptedDialogService();
    viewModel = TestWindows.NewPrimary(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    return window;
  }

  private static MapCanvas CanvasOf(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }

  private static void StartSystemInOrders(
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
  }

  [AvaloniaFact]
  public void GroupCodeByFolder_RedrawsTheBuildUnitByFolder()
  {
    // Given
    MainWindow window = ShowWindow(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs);
    StartSystemInOrders(window, viewModel, dialogs, Array.Empty<IntegrationDto>(), "api");
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("api"));
    CodeScopeRef apiScope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(api));
    CodeBoxRef shop = CodeBoxRef.ForNode(api, CodeKey.Parse("N:Shop"));
    CodeBoxRef ordersFolder = CodeBoxRef.ForNode(api, CodeKey.Parse("folder:Orders"));
    openSystem.AnswerCodeMap(request =>
    {
      bool isByFolder = request.Grouping == CodeGrouping.Folder;
      CodeBoxRef top = isByFolder ? ordersFolder : shop;
      CodeNodeKind kind = isByFolder ? CodeNodeKind.Folder : CodeNodeKind.Namespace;
      CodeBoxDto box = new CodeBoxDto(top, "Orders", "«x»", kind, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
      return new CodeMapDto(new[] { box }, Array.Empty<CodeLineDto>(), new[] { new CodeCrumbDto("api", apiScope) });
    });
    viewModel.Map.OpenCode(apiScope);
    Dispatcher.UIThread.RunJobs();
    MenuItem groupByFolder = window.FindControl<MenuItem>(MainWindow.GroupCodeByFolderMenuItemName)!;

    // When
    groupByFolder.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    MapCanvas canvas = CanvasOf(window);
    Assert.Equal(WindowText.GroupCodeByFolder, groupByFolder.Header);
    Assert.True(groupByFolder.IsChecked);
    Assert.Equal(new[] { MapBoxViewModel.KeyOf(ordersFolder) }, canvas.LaidOutBoxes.Keys);
  }

  [AvaloniaFact]
  public async Task GroupCodeByFolder_ShowsFoldersWithoutStar()
  {
    // Given
    MainWindow window = ShowWindow(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs);
    StartSystemInOrders(window, viewModel, dialogs, Array.Empty<IntegrationDto>(), "api");
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    await openSystem.Save("/systems/shop");
    Dispatcher.UIThread.RunJobs();
    MenuItem groupByFolder = window.FindControl<MenuItem>(MainWindow.GroupCodeByFolderMenuItemName)!;

    // When
    groupByFolder.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.True(groupByFolder.IsChecked);
    bool isUnsaved = window.Title!.StartsWith(WindowText.UnsavedMark, StringComparison.Ordinal);
    Assert.False(isUnsaved);
  }

  [AvaloniaFact]
  public void ShowPlatformLibraries_ShowsThePlatformBox()
  {
    // Given
    MainWindow window = ShowWindow(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs);
    StartSystemInOrders(window, viewModel, dialogs, Array.Empty<IntegrationDto>(), "api");
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("api"));
    CodeScopeRef apiScope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(api));
    CodeBoxRef console = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage("system.console@10.0.0"));
    openSystem.AnswerCodeMap(request =>
    {
      CodeBoxDto box = new CodeBoxDto(console, "System.Console", "«external package»", null, CodeOwnership.External, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
      IReadOnlyList<CodeBoxDto> boxes = request.ShowsPlatformLibraries ? new[] { box } : Array.Empty<CodeBoxDto>();
      return new CodeMapDto(boxes, Array.Empty<CodeLineDto>(), new[] { new CodeCrumbDto("api", apiScope) });
    });
    viewModel.Map.OpenCode(apiScope);
    Dispatcher.UIThread.RunJobs();
    MenuItem showPlatform = window.FindControl<MenuItem>(MainWindow.ShowPlatformLibrariesMenuItemName)!;
    MapCanvas canvas = CanvasOf(window);
    int boxesBefore = canvas.LaidOutBoxes.Count;

    // When
    showPlatform.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(WindowText.ShowPlatformLibraries, showPlatform.Header);
    Assert.Equal(0, boxesBefore);
    Assert.True(showPlatform.IsChecked);
    Assert.Equal(new[] { MapBoxViewModel.KeyOf(console) }, canvas.LaidOutBoxes.Keys);
  }

  [AvaloniaFact]
  public void ShowExternalPackages_Unchecked_HidesThePackageBox()
  {
    // Given
    MainWindow window = ShowWindow(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs);
    StartSystemInOrders(window, viewModel, dialogs, Array.Empty<IntegrationDto>(), "api");
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("api"));
    CodeScopeRef apiScope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(api));
    CodeBoxRef json = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage("json@1.0.0"));
    openSystem.AnswerCodeMap(request =>
    {
      CodeBoxDto box = new CodeBoxDto(json, "Json", "«external package»", null, CodeOwnership.External, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
      IReadOnlyList<CodeBoxDto> boxes = request.ShowsExternalPackages ? new[] { box } : Array.Empty<CodeBoxDto>();
      return new CodeMapDto(boxes, Array.Empty<CodeLineDto>(), new[] { new CodeCrumbDto("api", apiScope) });
    });
    viewModel.Map.OpenCode(apiScope);
    Dispatcher.UIThread.RunJobs();
    MenuItem showPackages = window.FindControl<MenuItem>(MainWindow.ShowExternalPackagesMenuItemName)!;
    MapCanvas canvas = CanvasOf(window);
    bool isCheckedAtFirst = showPackages.IsChecked;
    int boxesBefore = canvas.LaidOutBoxes.Count;

    // When
    showPackages.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(WindowText.ShowExternalPackages, showPackages.Header);
    Assert.True(isCheckedAtFirst);
    Assert.False(showPackages.IsChecked);
    Assert.Equal(1, boxesBefore);
    Assert.Empty(canvas.LaidOutBoxes);
  }

  [AvaloniaFact]
  public void ShowOtherBuildUnits_Unchecked_HidesTheOtherBuildUnitsBox()
  {
    // Given
    MainWindow window = ShowWindow(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs);
    StartSystemInOrders(window, viewModel, dialogs, Array.Empty<IntegrationDto>(), "api", "core");
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("api"));
    CodeScopeRef apiScope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(api));
    CodeBoxRef core = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("core")));
    openSystem.AnswerCodeMap(request =>
    {
      CodeBoxDto box = new CodeBoxDto(core, "core", "«build unit»", null, CodeOwnership.OtherOwned, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
      IReadOnlyList<CodeBoxDto> boxes = request.ShowsOtherBuildUnits ? new[] { box } : Array.Empty<CodeBoxDto>();
      return new CodeMapDto(boxes, Array.Empty<CodeLineDto>(), new[] { new CodeCrumbDto("api", apiScope) });
    });
    viewModel.Map.OpenCode(apiScope);
    Dispatcher.UIThread.RunJobs();
    MenuItem showOthers = window.FindControl<MenuItem>(MainWindow.ShowOtherBuildUnitsMenuItemName)!;
    MapCanvas canvas = CanvasOf(window);
    bool isCheckedAtFirst = showOthers.IsChecked;
    int boxesBefore = canvas.LaidOutBoxes.Count;

    // When
    showOthers.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(WindowText.ShowOtherBuildUnits, showOthers.Header);
    Assert.True(isCheckedAtFirst);
    Assert.False(showOthers.IsChecked);
    Assert.Equal(1, boxesBefore);
    Assert.Empty(canvas.LaidOutBoxes);
  }

  [AvaloniaFact]
  public void ArchitecturalShapeView_TurnedOff_PutsNodesBackInTheirParents()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out _, out _);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    CodeBoxDto orders = RegionBoxes.Box(CodeOwnerRef.ForComponent(MapWindowDriver.OrdersId), "Orders");
    openSystem.AnswerCodeMap(request => request.ShowsRegions ? RegionBoxes.Map(RegionBoxes.Circle("domain", orders)) : RegionBoxes.Map());
    viewModel.Map.Level.Refresh();
    Dispatcher.UIThread.RunJobs();
    MenuItem shapeView = window.FindControl<MenuItem>(MainWindow.ArchitecturalShapeViewMenuItemName)!;
    MapCanvas canvas = CanvasOf(window);
    bool isCheckedAtFirst = shapeView.IsChecked;
    bool isRegionDrawnAtFirst = canvas.LaidOutBoxes.ContainsKey(RegionBoxes.KeyOf("domain"));

    // When
    shapeView.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(WindowText.ArchitecturalShapeView, shapeView.Header);
    Assert.True(isCheckedAtFirst);
    Assert.True(isRegionDrawnAtFirst);
    Assert.False(shapeView.IsChecked);
    Assert.DoesNotContain(RegionBoxes.KeyOf("domain"), canvas.LaidOutBoxes.Keys);
    Assert.Contains(MapWindowDriver.OrdersId.Value, canvas.LaidOutBoxes.Keys);
  }

  [AvaloniaFact]
  public void ShowOnlyDiffs_UnderAPlan_HidesUnchangedBoxesAndTurningItOffBringsThemBack()
  {
    // Given
    MainWindow window = ShowWindow(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs);
    StartSystemInOrders(window, viewModel, dialogs, Array.Empty<IntegrationDto>(), "api", "core");
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    CodeBoxRef api = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("api")));
    CodeBoxRef core = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("core")));
    CodeBoxDto apiBox = new CodeBoxDto(api, "api", "«build unit»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    CodeBoxDto coreBox = new CodeBoxDto(core, "core", "«build unit»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    openSystem.ScriptCodeMap(CodeScopeRef.ForComponent(OrdersId), new CodeMapDto(new[] { apiBox, coreBox }, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>()));
    openSystem.OutsideDiffs.Add(core);
    ItemId planId = ItemId.Parse("add-payments");
    openSystem.StartWithPlans(new PlanDto(planId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(planId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(planId));
    Dispatcher.UIThread.RunJobs();
    MenuItem diffsOnly = window.FindControl<MenuItem>(MainWindow.ShowOnlyDiffsMenuItemName)!;
    MapCanvas canvas = CanvasOf(window);

    // When
    diffsOnly.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();
    List<string> keysWhileOn = canvas.LaidOutBoxes.Keys.ToList();
    bool isCheckedWhileOn = diffsOnly.IsChecked;
    diffsOnly.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(WindowText.ShowOnlyDiffs, diffsOnly.Header);
    Assert.True(isCheckedWhileOn);
    Assert.Equal(new[] { "api" }, keysWhileOn);
    Assert.False(diffsOnly.IsChecked);
    Assert.Equal(new[] { "api", "core" }, canvas.LaidOutBoxes.Keys.Order());
  }

  [AvaloniaFact]
  public void DiffsSubmenu_IsHiddenWithNoPlanOpenAndClosingThePlanTurnsShowOnlyDiffsOff()
  {
    // Given
    MainWindow window = ShowWindow(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs);
    StartSystemInOrders(window, viewModel, dialogs, Array.Empty<IntegrationDto>(), "api");
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    MenuItem diffs = window.FindControl<MenuItem>(MainWindow.DiffsMenuItemName)!;
    MenuItem diffsOnly = window.FindControl<MenuItem>(MainWindow.ShowOnlyDiffsMenuItemName)!;
    MenuItem primarilyNodes = window.FindControl<MenuItem>(MainWindow.PrimarilyNodesMenuItemName)!;
    MenuItem showRemoved = window.FindControl<MenuItem>(MainWindow.ShowRemovedMenuItemName)!;
    MenuItem expandDiffs = window.FindControl<MenuItem>(MainWindow.ExpandDiffsMenuItemName)!;
    bool isVisibleWithNoPlan = diffs.IsVisible;
    ItemId planId = ItemId.Parse("add-payments");
    openSystem.StartWithPlans(new PlanDto(planId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(planId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(planId));
    Dispatcher.UIThread.RunJobs();
    diffsOnly.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();
    bool isCheckedUnderThePlan = diffsOnly.IsChecked;
    bool isVisibleUnderThePlan = diffs.IsVisible;

    // When
    openSystem.ClosePlan();
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(WindowText.Diffs, diffs.Header);
    Assert.Equal(new object[] { diffsOnly, primarilyNodes, showRemoved, expandDiffs }, diffs.Items.Cast<object>());
    Assert.False(isVisibleWithNoPlan);
    Assert.True(isVisibleUnderThePlan);
    Assert.True(isCheckedUnderThePlan);
    Assert.False(diffs.IsVisible);
    Assert.False(diffsOnly.IsChecked);
    Assert.False(viewModel.IsDiffsOnly);
  }

  [AvaloniaFact]
  public void PrimarilyNodes_WhileShowingOnlyDiffs_HidesUnchangedTargetsRightAway()
  {
    // Given
    MainWindow window = ShowWindow(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs);
    StartSystemInOrders(window, viewModel, dialogs, Array.Empty<IntegrationDto>(), "api", "core");
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    CodeBoxRef api = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("api")));
    CodeBoxRef core = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("core")));
    CodeBoxDto apiBox = new CodeBoxDto(api, "api", "«build unit»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    CodeBoxDto coreBox = new CodeBoxDto(core, "core", "«build unit»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    openSystem.ScriptCodeMap(CodeScopeRef.ForComponent(OrdersId), new CodeMapDto(new[] { apiBox, coreBox }, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>()));
    openSystem.OutsidePrimaryDiffs.Add(core);
    ItemId planId = ItemId.Parse("add-payments");
    openSystem.StartWithPlans(new PlanDto(planId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(planId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(planId));
    Dispatcher.UIThread.RunJobs();
    MenuItem showOnlyDiffs = window.FindControl<MenuItem>(MainWindow.ShowOnlyDiffsMenuItemName)!;
    MenuItem primarilyNodes = window.FindControl<MenuItem>(MainWindow.PrimarilyNodesMenuItemName)!;
    MapCanvas canvas = CanvasOf(window);
    showOnlyDiffs.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();
    List<string> keysBefore = canvas.LaidOutBoxes.Keys.Order().ToList();
    bool isCheckedAtFirst = primarilyNodes.IsChecked;

    // When
    primarilyNodes.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(WindowText.PrimarilyNodes, primarilyNodes.Header);
    Assert.Equal(new[] { "api", "core" }, keysBefore);
    Assert.False(isCheckedAtFirst);
    Assert.True(primarilyNodes.IsChecked);
    Assert.Equal(new[] { "api" }, canvas.LaidOutBoxes.Keys);
  }

  [AvaloniaFact]
  public void ShowRemoved_UnderAPlan_IsCheckedAtFirstAndTurningItOffHidesRemovedBoxesRightAway()
  {
    // Given
    MainWindow window = ShowWindow(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs);
    StartSystemInOrders(window, viewModel, dialogs, Array.Empty<IntegrationDto>(), "api");
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    PlanStatusDto removed = new PlanStatusDto(new[] { PlanStatus.Removed }, null);
    openSystem.StartWithExternalSystems(
      new ExternalSystemDto(ItemId.Parse("payments"), "Payments", null),
      new ExternalSystemDto(ItemId.Parse("email"), "Email", null, removed));
    ItemId planId = ItemId.Parse("add-payments");
    openSystem.StartWithPlans(new PlanDto(planId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(planId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(planId));
    viewModel.Map.Navigator.Open(MapPlace.World, OpenWay.InPlace);
    Dispatcher.UIThread.RunJobs();
    MenuItem showRemoved = window.FindControl<MenuItem>(MainWindow.ShowRemovedMenuItemName)!;
    MapCanvas canvas = CanvasOf(window);
    List<string> keysBefore = canvas.LaidOutBoxes.Keys.Order().ToList();
    bool isCheckedAtFirst = showRemoved.IsChecked;

    // When
    showRemoved.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(WindowText.ShowRemoved, showRemoved.Header);
    Assert.Contains("email", keysBefore);
    Assert.True(isCheckedAtFirst);
    Assert.False(showRemoved.IsChecked);
    Assert.DoesNotContain("email", canvas.LaidOutBoxes.Keys);
    Assert.Contains("payments", canvas.LaidOutBoxes.Keys);
  }

  [AvaloniaFact]
  public void Layout_LeftToRight_LaysTheLevelOutAgainInColumns()
  {
    // Given
    MainWindow window = ShowWindow(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs);
    StartSystemInOrders(window, viewModel, dialogs, Array.Empty<IntegrationDto>(), "data", "domain", "web");
    MapCanvas canvas = CanvasOf(window);
    MenuItem layout = window.FindControl<MenuItem>(MainWindow.LayoutMenuItemName)!;
    MenuItem topToBottom = window.FindControl<MenuItem>(MainWindow.LayoutTopToBottomMenuItemName)!;
    MenuItem leftToRight = window.FindControl<MenuItem>(MainWindow.LayoutLeftToRightMenuItemName)!;
    bool isInARowAtFirst = canvas.LaidOutBoxes["data"].Top == canvas.LaidOutBoxes["domain"].Top;
    bool isTopToBottomCheckedAtFirst = topToBottom.IsChecked;
    dialogs.AnswerConfirm(true);

    // When
    leftToRight.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(new[] { DialogText.ChangeLayoutQuestion }, dialogs.ConfirmQuestionsAsked);
    Assert.Equal(WindowText.Layout, layout.Header);
    Assert.True(isInARowAtFirst);
    Assert.True(isTopToBottomCheckedAtFirst);
    Assert.True(leftToRight.IsChecked);
    Assert.False(topToBottom.IsChecked);
    Rect data = canvas.LaidOutBoxes["data"];
    Rect domain = canvas.LaidOutBoxes["domain"];
    Assert.Equal(data.Left, domain.Left);
    Assert.True(data.Bottom < domain.Top);
    Assert.True(data.Right < canvas.LaidOutBoxes["web"].Left);
  }

  [AvaloniaFact]
  public void ClickingTheShowItemsOneAfterAnother_KeepsTheViewMenuOpen()
  {
    // Given
    MainWindow window = ShowWindow(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs);
    StartSystemInOrders(window, viewModel, dialogs, Array.Empty<IntegrationDto>(), "api");
    MenuItem viewMenu = window.FindControl<MenuItem>(MainWindow.ViewMenuName)!;
    viewMenu.Open();
    Dispatcher.UIThread.RunJobs();
    MenuItem showPackages = window.FindControl<MenuItem>(MainWindow.ShowExternalPackagesMenuItemName)!;
    MenuItem showOthers = window.FindControl<MenuItem>(MainWindow.ShowOtherBuildUnitsMenuItemName)!;

    // When
    ClickMenuItem(showPackages);
    bool isOpenAfterFirst = viewMenu.IsSubMenuOpen;
    ClickMenuItem(showOthers);

    // Then
    Assert.True(isOpenAfterFirst);
    Assert.True(viewMenu.IsSubMenuOpen);
    Assert.False(viewModel.IsShowingExternalPackages);
    Assert.False(viewModel.IsShowingOtherBuildUnits);
  }

  [AvaloniaFact]
  public void ClickingALineLabelsPattern_KeepsTheMenusOpen()
  {
    // Given
    MainWindow window = ShowWindow(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs);
    StartSystemInOrders(window, viewModel, dialogs, new[] { PackageLink("web", "domain") }, "web", "domain");
    MenuItem viewMenu = window.FindControl<MenuItem>(MainWindow.ViewMenuName)!;
    MenuItem lineLabels = window.FindControl<MenuItem>(MainWindow.LineLabelsMenuItemName)!;
    viewMenu.Open();
    Dispatcher.UIThread.RunJobs();
    lineLabels.Open();
    Dispatcher.UIThread.RunJobs();
    MenuItem packageReference = lineLabels.GetRealizedContainers().OfType<MenuItem>().Single(item => Equals(item.Header, "package reference"));

    // When
    ClickMenuItem(packageReference);

    // Then
    Assert.True(viewMenu.IsSubMenuOpen);
    Assert.True(lineLabels.IsSubMenuOpen);
    Assert.False(packageReference.IsChecked);
  }

  [AvaloniaFact]
  public void EveryShowOrHideItem_StaysOpenOnClick_ButTheLayoutChoicesDoNot()
  {
    // Given
    MainWindow window = ShowWindow(out _, out _);
    string[] toggleNames =
    {
      MainWindow.GroupCodeByFolderMenuItemName,
      MainWindow.ShowExternalPackagesMenuItemName,
      MainWindow.ShowPlatformLibrariesMenuItemName,
      MainWindow.ShowOtherBuildUnitsMenuItemName,
    };

    // When
    List<MenuItem> toggles = toggleNames.Select(name => window.FindControl<MenuItem>(name)!).ToList();
    MenuItem topToBottom = window.FindControl<MenuItem>(MainWindow.LayoutTopToBottomMenuItemName)!;

    // Then
    Assert.All(toggles, item => Assert.True(item.StaysOpenOnClick));
    Assert.False(topToBottom.StaysOpenOnClick);
  }

  // Clicks a menu item with the mouse, in the popup that shows it, the way a user does.
  private static void ClickMenuItem(MenuItem item)
  {
    TopLevel popup = TopLevel.GetTopLevel(item)!;
    Point center = item.TranslatePoint(new Point(item.Bounds.Width / 2, item.Bounds.Height / 2), popup)!.Value;
    popup.MouseDown(center, MouseButton.Left);
    popup.MouseUp(center, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
  }

  [AvaloniaFact]
  public void CtrlApostrophe_HidesEveryConnection_AndShowAllConnectionsBringsThemBack()
  {
    // Given
    MainWindow window = ShowWindow(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs);
    StartSystemInOrders(window, viewModel, dialogs, new[] { PackageLink("web", "domain"), PackageLink("domain", "data") }, "web", "domain", "data");
    MapCanvas canvas = CanvasOf(window);
    MenuItem hideAll = window.FindControl<MenuItem>(MainWindow.HideAllConnectionsMenuItemName)!;
    MenuItem showAll = window.FindControl<MenuItem>(MainWindow.ShowAllConnectionsMenuItemName)!;
    int linesBefore = canvas.DrawnLines.Count;
    canvas.Focus();

    // When
    window.KeyPress(Key.OemQuotes, RawInputModifiers.Control, PhysicalKey.Quote, "'");
    Dispatcher.UIThread.RunJobs();
    int linesWhileHidden = canvas.DrawnLines.Count;
    showAll.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(WindowText.HideAllConnections, hideAll.Header);
    Assert.Equal(new KeyGesture(Key.OemQuotes, KeyModifiers.Control), hideAll.InputGesture);
    Assert.Equal(WindowText.ShowAllConnections, showAll.Header);
    Assert.Equal(2, linesBefore);
    Assert.Equal(0, linesWhileHidden);
    Assert.Equal(2, canvas.DrawnLines.Count);
  }

  [AvaloniaFact]
  public void RightClickABox_ShowConnectionsFrom_DrawsOnlyItsOutgoingLines_WhileTheRestAreHidden()
  {
    // Given
    MainWindow window = ShowWindow(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs);
    StartSystemInOrders(window, viewModel, dialogs, new[] { PackageLink("web", "domain"), PackageLink("domain", "data") }, "web", "domain", "data");
    MapCanvas canvas = CanvasOf(window);
    viewModel.Map!.Level.HideAllConnectionsCommand.Execute(null);
    Dispatcher.UIThread.RunJobs();
    Point domain = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes["domain"].Center);

    // When
    Point windowPoint = canvas.TranslatePoint(domain, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Right);
    window.MouseUp(windowPoint, MouseButton.Right);
    Dispatcher.UIThread.RunJobs();
    MenuItem showFrom = canvas.BoxMenu!.GetRealizedContainers().OfType<MenuItem>().Single(item => Equals(item.Header, MapText.ShowConnectionsFrom));
    showFrom.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    DrawnLine drawn = Assert.Single(canvas.DrawnLines);
    Assert.Equal(("domain", "data"), (drawn.Line.SourceKey, drawn.Line.TargetKey));
  }

  [AvaloniaFact]
  public void LineLabels_UncheckingAPattern_HidesItsLabels()
  {
    // Given
    MainWindow window = ShowWindow(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs);
    StartSystemInOrders(window, viewModel, dialogs, new[] { PackageLink("web", "domain") }, "web", "domain");
    MenuItem lineLabels = window.FindControl<MenuItem>(MainWindow.LineLabelsMenuItemName)!;
    window.FindControl<MenuItem>(MainWindow.ViewMenuName)!.Open();
    Dispatcher.UIThread.RunJobs();
    lineLabels.Open();
    Dispatcher.UIThread.RunJobs();
    List<MenuItem> patterns = lineLabels.GetRealizedContainers().OfType<MenuItem>().ToList();
    MenuItem packageReference = patterns.Single(item => Equals(item.Header, "package reference"));
    MapCanvas canvas = CanvasOf(window);
    bool isShownAtFirst = canvas.DrawnLines[0].IsLabelShown;

    // When
    packageReference.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(WindowText.LineLabels, lineLabels.Header);
    Assert.Equal(5, patterns.Count);
    Assert.True(isShownAtFirst);
    Assert.False(canvas.DrawnLines[0].IsLabelShown);
    Assert.False(packageReference.IsChecked);
  }

  [AvaloniaFact]
  public void LineLabels_HideAll_HidesEveryLabel_AndShowAllBringsThemBack()
  {
    // Given
    MainWindow window = ShowWindow(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs);
    StartSystemInOrders(window, viewModel, dialogs, new[] { PackageLink("web", "domain") }, "web", "domain");
    MenuItem lineLabels = window.FindControl<MenuItem>(MainWindow.LineLabelsMenuItemName)!;
    window.FindControl<MenuItem>(MainWindow.ViewMenuName)!.Open();
    Dispatcher.UIThread.RunJobs();
    lineLabels.Open();
    Dispatcher.UIThread.RunJobs();
    List<MenuItem> entries = lineLabels.GetRealizedContainers().OfType<MenuItem>().ToList();
    MenuItem hideAll = entries.Single(item => Equals(item.Header, WindowText.HideAllLineLabels));
    MenuItem showAll = entries.Single(item => Equals(item.Header, WindowText.ShowAllLineLabels));
    MapCanvas canvas = CanvasOf(window);

    // When
    ClickMenuItem(hideAll);
    bool isShownAfterHideAll = canvas.DrawnLines[0].IsLabelShown;
    bool areMenusOpenAfterHideAll = lineLabels.IsSubMenuOpen;
    ClickMenuItem(showAll);

    // Then
    Assert.False(isShownAfterHideAll);
    Assert.True(areMenusOpenAfterHideAll);
    Assert.True(canvas.DrawnLines[0].IsLabelShown);
    Assert.All(entries.Skip(2), item => Assert.True(item.IsChecked));
  }
}
