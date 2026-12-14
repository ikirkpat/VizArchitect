using Avalonia;
using Avalonia.Controls;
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

public class MethodFlowTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("api"));
  private static readonly CodeScopeRef ApiScope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(Api));
  private static readonly CodeBoxRef Order = CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Shop.Order"));
  private static readonly CodeBoxRef Place = CodeBoxRef.ForNode(Api, CodeKey.Parse("M:Shop.Order.Place"));
  private static readonly CodeBoxRef Store = CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Shop.Store"));
  private static readonly CodeBoxRef Save = CodeBoxRef.ForNode(Api, CodeKey.Parse("M:Shop.Store.Save"));

  [AvaloniaFact]
  public void DoubleClickMethod_ShowsItsFlowWithTheMemberInTheBreadcrumbs()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithOrdersAndItsApi(window, viewModel, dialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    CodeScopeRef orderScope = CodeScopeRef.ForBox(Order);
    CodeCrumbDto[] orderPath = { new CodeCrumbDto("Orders API", ApiScope), new CodeCrumbDto("Order", orderScope) };
    CodeBoxDto placeBox = new CodeBoxDto(Place, "Place()", "«method»", CodeNodeKind.Member, CodeOwnership.Viewed, false, false, false, Array.Empty<CodeBoxDto>(), null, null, false, HasFlow: true);
    openSystem.ScriptCodeMap(orderScope, new CodeMapDto(new[] { placeBox }, Array.Empty<CodeLineDto>(), orderPath));
    openSystem.ScriptMethodFlow(Place, PlaceFlow(orderPath));
    viewModel.Map.OpenCode(orderScope);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    MapCanvas canvas = CanvasOf(window);
    Point placeCenter = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(Place)].Center);

    // When
    DoubleClickAt(window, canvas, placeCenter);

    // Then
    Assert.Equal(Place, Assert.IsType<MethodFlowLevelViewModel>(canvas.Level).Member);
    Assert.Equal(BoxShape.Decision, canvas.ShapeOf("0.0.0"));
    Assert.Equal(BoxShape.Member, canvas.ShapeOf("0.0.0.0.0"));
    Assert.True(canvas.LaidOutBoxes["box-0"].Contains(canvas.LaidOutBoxes["0.0.0.0.0"]));
    Assert.True(canvas.LaidOutBoxes["0"].Bottom < canvas.LaidOutBoxes["0.0.0"].Top);
    Assert.Equal(new object?[] { MapText.World, "Shop", "Orders", "Orders API", "Order", "Place()" }, BreadcrumbButtons(window).Select(button => button.Content));
  }

  [AvaloniaFact]
  public void DoubleClickMethod_UnderAPlan_ShowsItsFlow()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithOrdersAndItsApi(window, viewModel, dialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    ItemId planId = ItemId.Parse("test");
    openSystem.StartWithPlans(new PlanDto(planId, "Test", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(planId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(planId));
    CodeScopeRef orderScope = CodeScopeRef.ForBox(Order);
    CodeCrumbDto[] orderPath = { new CodeCrumbDto("Orders API", ApiScope), new CodeCrumbDto("Order", orderScope) };
    PlanStatusDto unchanged = new PlanStatusDto(new[] { PlanStatus.Unchanged }, null);
    CodeBoxDto placeBox = new CodeBoxDto(Place, "Place()", "«method»", CodeNodeKind.Member, CodeOwnership.Viewed, false, false, false, Array.Empty<CodeBoxDto>(), null, null, false, PlanStatus: unchanged, HasFlow: true);
    openSystem.ScriptCodeMap(orderScope, new CodeMapDto(new[] { placeBox }, Array.Empty<CodeLineDto>(), orderPath));
    openSystem.ScriptMethodFlow(Place, PlaceFlow(orderPath));
    viewModel.Map.OpenCode(orderScope);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    MapCanvas canvas = CanvasOf(window);
    Point placeCenter = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(Place)].Center);

    // When
    DoubleClickAt(window, canvas, placeCenter);

    // Then
    Assert.Equal(Place, Assert.IsType<MethodFlowLevelViewModel>(canvas.Level).Member);
  }

  [AvaloniaFact]
  public void DoubleClickMethodWithNoFlow_SaysWhy()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithOrdersAndItsApi(window, viewModel, dialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    CodeScopeRef orderScope = CodeScopeRef.ForBox(Order);
    CodeCrumbDto[] orderPath = { new CodeCrumbDto("Orders API", ApiScope), new CodeCrumbDto("Order", orderScope) };
    CodeBoxDto placeBox = new CodeBoxDto(Place, "Place()", "«method»", CodeNodeKind.Member, CodeOwnership.Viewed, false, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    openSystem.ScriptCodeMap(orderScope, new CodeMapDto(new[] { placeBox }, Array.Empty<CodeLineDto>(), orderPath));
    viewModel.Map.OpenCode(orderScope);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    MapCanvas canvas = CanvasOf(window);
    Point placeCenter = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(Place)].Center);

    // When
    DoubleClickAt(window, canvas, placeCenter);

    // Then
    Assert.IsType<CodeLevelViewModel>(canvas.Level);
    Assert.Equal(new[] { FakeOpenSystem.NoScriptedFlowReason }, dialogs.ErrorsShown);
  }

  [AvaloniaFact]
  public void CollapseBranch_HidesItsNodes()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithOrdersAndItsApi(window, viewModel, dialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    CodeCrumbDto[] orderPath = { new CodeCrumbDto("Orders API", ApiScope), new CodeCrumbDto("Order", CodeScopeRef.ForBox(Order)) };
    openSystem.AnswerMethodFlow(request => request.Collapsed.Contains("0.0.0") ? CollapsedPlaceFlow(orderPath) : PlaceFlow(orderPath));
    viewModel.Map.OpenFlowLevel(Place);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    MapCanvas canvas = CanvasOf(window);
    bool wasShown = canvas.LaidOutBoxes.ContainsKey("0.0.0.0.0");

    // When
    ClickAt(window, canvas, canvas.ToggleSpotOf("0.0.0")!.Value.Center);
    window.UpdateLayout();

    // Then
    Assert.True(wasShown);
    Assert.False(canvas.LaidOutBoxes.ContainsKey("0.0.0.0.0"));
    Assert.False(canvas.LaidOutBoxes.ContainsKey("box-0"));
    Assert.NotNull(canvas.ToggleSpotOf("0.0.0"));
  }

  [AvaloniaFact]
  public void DragNode_ItsStepsAndTheirClassBoxFollowIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithOrdersAndItsApi(window, viewModel, dialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    CodeCrumbDto[] orderPath = { new CodeCrumbDto("Orders API", ApiScope), new CodeCrumbDto("Order", CodeScopeRef.ForBox(Order)) };
    openSystem.AnswerMethodFlow(request => PlaceFlow(orderPath));
    viewModel.Map.OpenFlowLevel(Place);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    MapCanvas canvas = CanvasOf(window);
    Rect root = canvas.LaidOutBoxes["0"];
    Rect valid = canvas.LaidOutBoxes["0.0.0"];
    Rect save = canvas.LaidOutBoxes["0.0.0.0.0"];
    Rect store = canvas.LaidOutBoxes["box-0"];
    Vector moved = new Vector(60, 40);

    // When
    DragFrom(window, canvas, valid.Center, moved);

    // Then
    Assert.Equal(valid.Translate(moved), canvas.LaidOutBoxes["0.0.0"]);
    Assert.Equal(save.Translate(moved), canvas.LaidOutBoxes["0.0.0.0.0"]);
    Assert.Equal(store.Translate(moved), canvas.LaidOutBoxes["box-0"]);
    Assert.Equal(root, canvas.LaidOutBoxes["0"]);
  }

  [AvaloniaFact]
  public void ScopeIntoMethod_UsedMembersStartClosed_OpeningOneShowsItsSteps()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithOrdersAndItsApi(window, viewModel, dialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    CodeCrumbDto[] orderPath = { new CodeCrumbDto("Orders API", ApiScope), new CodeCrumbDto("Order", CodeScopeRef.ForBox(Order)) };
    openSystem.AnswerMethodFlow(request => PlaceUsingSaveFlow(orderPath, request.Opened.Contains("0.0.0")));
    viewModel.Map.OpenFlowLevel(Place);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    MapCanvas canvas = CanvasOf(window);
    bool wasSaveStepShown = canvas.LaidOutBoxes.ContainsKey("0.0.0.0.0");

    // When
    ClickAt(window, canvas, canvas.ToggleSpotOf("0.0.0")!.Value.Center);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    Assert.False(wasSaveStepShown);
    Assert.True(canvas.LaidOutBoxes.ContainsKey("0.0.0.0.0"));
  }

  [AvaloniaFact]
  public void DoubleClickClassBox_ShowsItsTypesMembers()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithOrdersAndItsApi(window, viewModel, dialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    CodeScopeRef storeScope = CodeScopeRef.ForBox(Store);
    CodeCrumbDto[] orderPath = { new CodeCrumbDto("Orders API", ApiScope), new CodeCrumbDto("Order", CodeScopeRef.ForBox(Order)) };
    CodeCrumbDto[] storePath = { new CodeCrumbDto("Orders API", ApiScope), new CodeCrumbDto("Store", storeScope) };
    CodeBoxDto saveBox = new CodeBoxDto(Save, "Save()", "«method»", CodeNodeKind.Member, CodeOwnership.Viewed, false, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    openSystem.ScriptCodeMap(storeScope, new CodeMapDto(new[] { saveBox }, Array.Empty<CodeLineDto>(), storePath));
    openSystem.ScriptMethodFlow(Place, PlaceFlow(orderPath));
    viewModel.Map.OpenFlowLevel(Place);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    MapCanvas canvas = CanvasOf(window);
    Rect frame = canvas.LaidOutBoxes["box-0"];
    Point frameLabel = canvas.Viewport.ToScreenPoint(frame.TopLeft + new Vector(6, 6));

    // When
    DoubleClickAt(window, canvas, frameLabel);

    // Then
    CodeLevelViewModel storeLevel = Assert.IsType<CodeLevelViewModel>(canvas.Level);
    Assert.Equal(storeScope, storeLevel.Scope);
    Assert.True(canvas.LaidOutBoxes.ContainsKey(MapBoxViewModel.KeyOf(Save)));
  }

  [AvaloniaFact]
  public void SelectNode_HighlightsItsCopies()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithOrdersAndItsApi(window, viewModel, dialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    FlowNodeDto firstSave = Node("0.0.0", FlowNodeKind.MemberUse, "Save()", Save) with { CopyKey = "member:save" };
    FlowNodeDto valid = Node("0.0.1", FlowNodeKind.Decision, "valid", null);
    FlowNodeDto secondSave = Node("0.0.2", FlowNodeKind.MemberUse, "Save()", Save) with { CopyKey = "member:save" };
    FlowNodeDto root = Node("0", FlowNodeKind.Method, "Place()", Place, new FlowBranchDto(null, new[] { firstSave, valid, secondSave }));
    openSystem.ScriptMethodFlow(Place, new MethodFlowDto(root, Array.Empty<FlowClassBoxDto>(), Array.Empty<CodeCrumbDto>()));
    viewModel.Map.OpenFlowLevel(Place);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    MapCanvas canvas = CanvasOf(window);

    // When
    ClickAt(window, canvas, canvas.LaidOutBoxes["0.0.0"].Center);

    // Then
    Assert.Equal(BoxLook.Selected, canvas.LookOf("0.0.0"));
    Assert.Equal(BoxLook.Highlighted, canvas.LookOf("0.0.2"));
    Assert.Equal(BoxLook.Normal, canvas.LookOf("0.0.1"));
  }

  [AvaloniaFact]
  public void NodeMenu_HasOpenInEditor()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithOrdersAndItsApi(window, viewModel, dialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    CodeSpotDto spot = new CodeSpotDto(null, CodePath.Parse("Shop/Order.cs"), 14, null);
    FlowNodeDto valid = Node("0.0.0", FlowNodeKind.Decision, "valid", null) with { Spot = spot };
    FlowNodeDto root = Node("0", FlowNodeKind.Method, "Place()", Place, new FlowBranchDto(null, new[] { valid }));
    openSystem.ScriptMethodFlow(Place, new MethodFlowDto(root, Array.Empty<FlowClassBoxDto>(), Array.Empty<CodeCrumbDto>()));
    viewModel.Map.OpenFlowLevel(Place);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    MapCanvas canvas = CanvasOf(window);

    // When
    RightClickAt(window, canvas, canvas.LaidOutBoxes["0.0.0"].Center);

    // Then
    List<object?> headers = canvas.BoxMenu!.GetRealizedContainers().OfType<MenuItem>().Select(item => item.Header).ToList();
    Assert.Contains(MapText.OpenInEditor, headers);
  }

  // Place() as Core gives it with the "valid" decision collapsed: nothing under the decision.
  private static MethodFlowDto CollapsedPlaceFlow(CodeCrumbDto[] orderPath)
  {
    FlowNodeDto valid = Node("0.0.0", FlowNodeKind.Decision, "valid", null) with { IsCollapsed = true, CanCollapse = true };
    FlowNodeDto root = Node("0", FlowNodeKind.Method, "Place()", Place, new FlowBranchDto(null, new[] { valid }));
    CodeCrumbDto[] path = orderPath.Append(new CodeCrumbDto("Place()", CodeScopeRef.ForBox(Place))).ToArray();
    return new MethodFlowDto(root, Array.Empty<FlowClassBoxDto>(), path);
  }

  // Place() uses Save(), as Core gives it: Save()'s own flow (one return) shows only once opened.
  private static MethodFlowDto PlaceUsingSaveFlow(CodeCrumbDto[] orderPath, bool isSaveOpen)
  {
    FlowBranchDto[] saveBranches = isSaveOpen
      ? new[] { new FlowBranchDto(null, new[] { Node("0.0.0.0.0", FlowNodeKind.Exit, "return", null) }) }
      : Array.Empty<FlowBranchDto>();
    FlowNodeDto save = Node("0.0.0", FlowNodeKind.MemberUse, "Save()", Save, saveBranches) with { IsCollapsed = !isSaveOpen, CanCollapse = true };
    FlowNodeDto root = Node("0", FlowNodeKind.Method, "Place()", Place, new FlowBranchDto(null, new[] { save }));
    CodeCrumbDto[] path = orderPath.Append(new CodeCrumbDto("Place()", CodeScopeRef.ForBox(Place))).ToArray();
    return new MethodFlowDto(root, Array.Empty<FlowClassBoxDto>(), path);
  }

  // Place() decides whether the order is valid, and saves it to the store if it is.
  private static MethodFlowDto PlaceFlow(CodeCrumbDto[] orderPath)
  {
    FlowNodeDto save = Node("0.0.0.0.0", FlowNodeKind.MemberUse, "Save()", Save) with { ClassBoxId = "box-0" };
    FlowNodeDto valid = Node("0.0.0", FlowNodeKind.Decision, "valid", null, new FlowBranchDto("valid", new[] { save }));
    FlowNodeDto root = Node("0", FlowNodeKind.Method, "Place()", Place, new FlowBranchDto(null, new[] { valid }));
    FlowClassBoxDto store = new FlowClassBoxDto("box-0", "Orders API › Shop.Store", Store, "type:store", null);
    CodeCrumbDto[] path = orderPath.Append(new CodeCrumbDto("Place()", CodeScopeRef.ForBox(Place))).ToArray();
    return new MethodFlowDto(root, new[] { store }, path);
  }

  private static FlowNodeDto Node(string path, FlowNodeKind kind, string name, CodeBoxRef? box, params FlowBranchDto[] branches)
  {
    return new FlowNodeDto(path, "step:" + path, kind, name, null, box, null, branches, null, false, branches.Length > 0, null, null, null);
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

  // Drags from a map point by a distance on screen; at zoom 1 that's the same distance on the map.
  private static void DragFrom(MainWindow window, MapCanvas canvas, Point mapPoint, Vector distance)
  {
    Point start = canvas.TranslatePoint(canvas.Viewport.ToScreenPoint(mapPoint), window)!.Value;
    Point end = start + distance;
    window.MouseDown(start, MouseButton.Left);
    window.MouseMove(start + (distance / 2), RawInputModifiers.LeftMouseButton);
    window.MouseMove(end, RawInputModifiers.LeftMouseButton);
    window.MouseUp(end, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }

  private static void ClickAt(MainWindow window, MapCanvas canvas, Point mapPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvas.Viewport.ToScreenPoint(mapPoint), window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Left);
    window.MouseUp(windowPoint, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
  }

  private static void RightClickAt(MainWindow window, MapCanvas canvas, Point mapPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvas.Viewport.ToScreenPoint(mapPoint), window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Right);
    window.MouseUp(windowPoint, MouseButton.Right);
    Dispatcher.UIThread.RunJobs();
  }

  private static List<Button> BreadcrumbButtons(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    ItemsControl breadcrumbs = mapView.FindControl<ItemsControl>(SystemMapView.BreadcrumbsName)!;
    return breadcrumbs.GetVisualDescendants().OfType<Button>().ToList();
  }

  private static MapCanvas CanvasOf(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }

  private static MainWindowViewModel NewMainWindowViewModel(ScriptedDialogService dialogs)
  {
    FakeSystemSessions sessions = new FakeSystemSessions();
    return new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
  }

  private static void StartSystemWithOrdersAndItsApi(MainWindow window, MainWindowViewModel viewModel, ScriptedDialogService dialogs)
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
