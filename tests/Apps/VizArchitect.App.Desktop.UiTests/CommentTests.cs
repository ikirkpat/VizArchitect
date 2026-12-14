using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using Markdown.Avalonia;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class CommentTests
{
  private const string OrdersKey = "orders";
  private const string BillingKey = "billing";
  private static readonly ItemId OrdersId = ItemId.Parse(OrdersKey);
  private static readonly ItemId BillingId = ItemId.Parse(BillingKey);
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("api"));
  private static readonly CodeScopeRef ApiScope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(Api));
  private static readonly CodeBoxRef Order = CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Shop.Order"));
  private static readonly CodeBoxRef Save = CodeBoxRef.ForNode(Api, CodeKey.Parse("M:Shop.Order.Save"));

  [AvaloniaFact]
  public async Task CommentOnABox_SavesAThreadOnIt()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem, ScriptedDialogService dialogs) = NewShopUnderAPlan();
    MainWindow window = await OpenShop(viewModel);
    MapCanvas canvas = CanvasOf(window);
    dialogs.AnswerComment("Why?");
    RightClickAt(window, canvas, BoxCenter(canvas, OrdersKey));

    // When
    await Choose(window, canvas.BoxMenu!, MapText.Comment);

    // Then
    NoteWrite write = Assert.Single(openSystem.NoteWrites);
    NoteTargetRef orders = NoteTargetRef.ForItem(PlanItemRef.ForComponent(OrdersId));
    Assert.Equal(new object?[] { ThreadPlaceDto.OnItems(new[] { orders }), "Why?" }, write.Arguments);
    Assert.False(window.Title!.StartsWith("* ", StringComparison.Ordinal));
  }

  [AvaloniaFact]
  public async Task CommentOnEmptySpace_SavesAnInsideThread()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem, ScriptedDialogService dialogs) = NewShopUnderAPlan();
    MainWindow window = await OpenShop(viewModel);
    MapCanvas canvas = CanvasOf(window);
    dialogs.AnswerComment("About the system");
    RightClickAt(window, canvas, new Point(5, 5));

    // When
    await Choose(window, canvas.MapMenu!, MapText.Comment);

    // Then
    NoteWrite write = Assert.Single(openSystem.NoteWrites);
    Assert.Equal(ThreadPlaceDto.InsideOf(PlanItemRef.ForSystem(openSystem.Current.Id)), write.Arguments[0]);
  }

  [AvaloniaFact]
  public async Task CommentOnASelection_SavesOneThreadOnAll()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem, ScriptedDialogService dialogs) = NewShopUnderAPlan();
    MainWindow window = await OpenShop(viewModel);
    MapCanvas canvas = CanvasOf(window);
    dialogs.AnswerComment("Why these?");
    ClickAt(window, canvas, BoxCenter(canvas, OrdersKey), RawInputModifiers.None);
    ClickAt(window, canvas, LineMiddle(canvas), RawInputModifiers.Control);
    RightClickAt(window, canvas, BoxCenter(canvas, OrdersKey));

    // When
    await Choose(window, canvas.BoxMenu!, MapText.Comment);

    // Then
    NoteWrite write = Assert.Single(openSystem.NoteWrites);
    ThreadPlaceDto place = Assert.IsType<ThreadPlaceDto>(write.Arguments[0]);
    Assert.Equal(2, place.Targets.Count);
    Assert.Equal(NoteTargetRef.ForItem(PlanItemRef.ForComponent(OrdersId)), place.Targets[0]);
    Assert.NotNull(place.Targets[1].Line);
  }

  [AvaloniaFact]
  public async Task PlanWithThreads_ShowsAMarkerWithACountNextToTheBox()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem, _) = NewShopUnderAPlan();
    MainWindow window = await OpenShop(viewModel);
    MapCanvas canvas = CanvasOf(window);

    // When
    openSystem.RaiseNotesChanged(ThreadOn("t-1", OrdersTarget), ThreadOn("t-2", OrdersTarget));
    Dispatcher.UIThread.RunJobs();

    // Then
    CommentMarker marker = Assert.Single(canvas.CommentMarkers);
    Assert.Equal(OrdersKey, marker.AnchorKey);
    Assert.Equal(2, marker.Count);
    Assert.Equal(canvas.LaidOutBoxes[OrdersKey].TopRight, marker.Spot);
  }

  [AvaloniaFact]
  public async Task ClickMarker_OpensItsThreadsBesideIt_ClickAgainCloses()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem, _) = NewShopUnderAPlan();
    MainWindow window = await OpenShop(viewModel);
    MapCanvas canvas = CanvasOf(window);
    NoteTargetRef billing = NoteTargetRef.ForItem(PlanItemRef.ForComponent(BillingId));
    openSystem.RaiseNotesChanged(ThreadOn("t-1", OrdersTarget, billing) with { Comment = Note("n-1", "Why **this**?") });
    Dispatcher.UIThread.RunJobs();
    CommentMarker marker = Assert.Single(canvas.CommentMarkers);

    // When
    ClickAt(window, canvas, canvas.ScreenSpotOf(marker), RawInputModifiers.None);
    window.UpdateLayout();
    CommentThreadView shown = Assert.Single(ThreadViewsOf(window));
    MarkdownScrollViewer text = shown.GetVisualDescendants().OfType<MarkdownScrollViewer>().Single();
    BoxLook billingLook = canvas.LookOf(BillingKey);
    ClickAt(window, canvas, canvas.ScreenSpotOf(marker), RawInputModifiers.None);
    window.UpdateLayout();

    // Then
    Assert.Equal("Why **this**?", text.Markdown);
    Assert.Contains(shown.GetVisualDescendants().OfType<TextBlock>(), block => block.Text == FakeOpenSystem.NoteAuthor.Name);
    Assert.Equal(BoxLook.Highlighted, billingLook);
    Assert.Empty(ThreadViewsOf(window));
    Assert.Equal(BoxLook.Normal, canvas.LookOf(BillingKey));
  }

  [AvaloniaFact]
  public async Task InsideThread_ShowsInTheCornerOnlyInsideItsScope()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem, _) = NewShopUnderAPlan();
    MainWindow window = await OpenShop(viewModel);
    MapCanvas canvas = CanvasOf(window);
    ThreadPlaceDto insideShop = ThreadPlaceDto.InsideOf(PlanItemRef.ForSystem(openSystem.Current.Id));
    openSystem.RaiseNotesChanged(new ThreadDto("t-1", insideShop, Note("n-1", "About the shop"), Array.Empty<NoteDto>()));
    Dispatcher.UIThread.RunJobs();
    CommentMarker onSystemLevel = Assert.Single(canvas.CommentMarkers);

    // When
    viewModel.Map!.OpenComponent(OrdersId);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    Assert.True(onSystemLevel.IsInside);
    Point corner = canvas.ScreenSpotOf(onSystemLevel);
    Assert.True(corner.X > canvas.Bounds.Width / 2 && corner.Y < canvas.Bounds.Height / 2);
    Assert.Empty(canvas.CommentMarkers);
  }

  [AvaloniaFact]
  public async Task ScopedIntoACommentedBox_NoMarkerForItsOwnThread()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem, _) = NewShopUnderAPlan();
    MainWindow window = await OpenShop(viewModel);
    MapCanvas canvas = CanvasOf(window);
    openSystem.RaiseNotesChanged(ThreadOn("t-1", OrdersTarget));
    Dispatcher.UIThread.RunJobs();
    bool wasShown = canvas.CommentMarkers.Count == 1;

    // When
    viewModel.Map!.OpenComponent(OrdersId);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    Assert.True(wasShown);
    Assert.Empty(canvas.CommentMarkers);
  }

  [AvaloniaFact]
  public async Task ClosePlan_RemovesTheMarkers()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem, _) = NewShopUnderAPlan();
    MainWindow window = await OpenShop(viewModel);
    MapCanvas canvas = CanvasOf(window);
    openSystem.RaiseNotesChanged(ThreadOn("t-1", OrdersTarget));
    Dispatcher.UIThread.RunJobs();
    ClickAt(window, canvas, canvas.ScreenSpotOf(canvas.CommentMarkers[0]), RawInputModifiers.None);
    window.UpdateLayout();

    // When
    openSystem.ClosePlan();
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    Assert.Empty(canvas.CommentMarkers);
    Assert.Empty(ThreadViewsOf(window));
  }

  [AvaloniaFact]
  public void CollapsedBox_HidesMarkersOfWhatsInside()
  {
    // Given
    MapCanvas canvas = ShowApiLevelUnderAPlan(out MainWindow window, out FakeOpenSystem openSystem);
    string orderKey = MapBoxViewModel.KeyOf(Order);
    ClickAt(window, canvas, canvas.ToggleSpotOf(orderKey)!.Value.Center, RawInputModifiers.None);
    openSystem.RaiseNotesChanged(ThreadOn("t-1", NoteTargetRef.ForItem(PlanItemRef.ForBox(ItemKind.Member, Save))));
    Dispatcher.UIThread.RunJobs();
    string? anchorWhileOpen = canvas.CommentMarkers.SingleOrDefault()?.AnchorKey;

    // When
    ClickAt(window, canvas, canvas.ToggleSpotOf(orderKey)!.Value.Center, RawInputModifiers.None);
    window.UpdateLayout();

    // Then
    Assert.Equal(MapBoxViewModel.KeyOf(Save), anchorWhileOpen);
    Assert.Empty(canvas.CommentMarkers);
  }

  private static NoteTargetRef OrdersTarget => NoteTargetRef.ForItem(PlanItemRef.ForComponent(OrdersId));

  private static ThreadDto ThreadOn(string id, params NoteTargetRef[] targets)
  {
    return new ThreadDto(id, ThreadPlaceDto.OnItems(targets), Note("n-" + id, "Why?"), Array.Empty<NoteDto>());
  }

  private static NoteDto Note(string id, string text) => new NoteDto(id, text, FakeOpenSystem.NoteAuthor, DateTimeOffset.UnixEpoch, null, true);

  private static IReadOnlyList<CommentThreadView> ThreadViewsOf(MainWindow window)
  {
    return window.GetVisualDescendants().OfType<CommentThreadView>().ToList();
  }

  // The API build unit's level, with the Order type (holding Save) closed, under an open plan.
  private static MapCanvas ShowApiLevelUnderAPlan(out MainWindow window, out FakeOpenSystem openSystem)
  {
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = new AppSessionViewModel(new FakeSystemSessions(), dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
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

    openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    openSystem.AnswerCodeMap(request => ApiMapFor(request));
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(PlanId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId));
    viewModel.Map.OpenCode(ApiScope);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }

  private static CodeMapDto ApiMapFor(CodeMapRequest request)
  {
    CodeBoxDto save = new CodeBoxDto(Save, "Save()", "«method»", CodeNodeKind.Member, CodeOwnership.Viewed, false, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    bool isExpanded = request.Expanded.Contains(Order);
    IReadOnlyList<CodeBoxDto> children = isExpanded ? new[] { save } : Array.Empty<CodeBoxDto>();
    CodeBoxDto order = new CodeBoxDto(Order, "Order", "«class»", CodeNodeKind.Type, CodeOwnership.Viewed, true, isExpanded, false, children, null, null, false);
    return new CodeMapDto(new[] { order }, Array.Empty<CodeLineDto>(), new[] { new CodeCrumbDto("Orders API", ApiScope) });
  }

  // The shop with Orders → Billing on its System level, under an open plan.
  private static (MainWindowViewModel ViewModel, FakeOpenSystem OpenSystem, ScriptedDialogService Dialogs) NewShopUnderAPlan()
  {
    string folderPath = Path.GetFullPath("/systems/shop");
    ComponentDto[] components =
    {
      new ComponentDto(OrdersId, "Orders", null, Array.Empty<BuildUnitDto>(), null),
      new ComponentDto(BillingId, "Billing", null, Array.Empty<BuildUnitDto>(), null),
    };
    SystemDto shop = FakeOpenSystem.NewSystem().Current with { Components = components };
    FakeOpenSystem openSystem = new FakeOpenSystem(shop, folderPath, false);
    CodeBoxRef orders = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(OrdersId));
    CodeBoxRef billing = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(BillingId));
    CodeBoxDto[] boxes =
    {
      new CodeBoxDto(orders, "Orders", "«component»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false),
      new CodeBoxDto(billing, "Billing", "«component»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false),
    };
    CodeLineDto line = new CodeLineDto(orders, billing, "calls", 1, null, IsRollUp: true);
    openSystem.ScriptCodeMap(CodeScopeRef.ForSystem(), new CodeMapDto(boxes, new[] { line }, Array.Empty<CodeCrumbDto>()));
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(PlanId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId));

    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutSystem(folderPath, openSystem);
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerSystemFileToOpen(folderPath);
    MainWindowViewModel viewModel = new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
    return (viewModel, openSystem, dialogs);
  }

  private static async Task Choose(MainWindow window, ContextMenu menu, string header)
  {
    MenuItem item = menu.GetRealizedContainers().OfType<MenuItem>().Single(candidate => Equals(candidate.Header, header));
    await ((IAsyncRelayCommand)item.Command!).ExecuteAsync(item.CommandParameter);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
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

  private static MapCanvas CanvasOf(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }

  private static Point BoxCenter(MapCanvas canvas, string key) => canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[key].Center);

  private static Point LineMiddle(MapCanvas canvas) => canvas.Viewport.ToScreenPoint(LinkGeometry.LabelSpot(canvas.DrawnLines[0].Ends));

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
}
