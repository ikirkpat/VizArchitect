using VizArchitect.App.Desktop.Text;
using Avalonia.Input;
using Avalonia.Headless;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class PlanCommentsListTests
{
  [AvaloniaFact]
  public async Task CtrlClickRow_OpensThreadInNewTab()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem) = NewShop();
    ListedThreadDto first = ListedOn("t-1", "Orders", OrdersId);
    openSystem.ListedThreads = new[] { first };
    MainWindow window = await OpenShop(viewModel);
    Settle(window, () => openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId)));
    Settle(window, () => openSystem.RaiseNotesChanged(first.Thread));
    Settle(window, () => viewModel.Map!.OpenComponent(OrdersId));
    Button row = Assert.Single(RowButtons(CommentsListOf(window)));
    Point center = row.TranslatePoint(new Point(row.Bounds.Width / 2, row.Bounds.Height / 2), window)!.Value;

    // When
    window.MouseDown(center, MouseButton.Left, RawInputModifiers.Control);
    window.MouseUp(center, MouseButton.Left, RawInputModifiers.Control);
    Settle(window, () => { });

    // Then
    MapTabsViewModel tabs = viewModel.Map!.Tabs;
    Assert.Equal(2, tabs.Tabs.Count);
    Assert.Same(tabs.Tabs[1], tabs.Active);
    Assert.IsType<SystemLevelViewModel>(viewModel.Map.Level);
    Assert.True(viewModel.Map.Level.Selection.Contains("orders"));
  }

  private static readonly ItemId ShopId = ItemId.Parse("shop");
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId BillingId = ItemId.Parse("billing");
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");
  private static readonly ItemId ReferencesId = ItemId.Parse("references");
  private static readonly NoteAuthorDto Dana = new NoteAuthorDto("dana@example.com", false);
  private static readonly NoteAuthorDto Agent = new NoteAuthorDto("agent@example.com", true);

  [AvaloniaFact]
  public async Task OpeningAPlanWithThreads_ShowsTheCommentsHeadingAndARowPerThread()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem) = NewShop();
    openSystem.ListedThreads = new[]
    {
      ListedOn("t-1", "Orders", OrdersId, Agent),
      ListedOn("t-2", "Billing", BillingId),
    };
    MainWindow window = await OpenShop(viewModel);

    // When
    Settle(window, () => openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId)));

    // Then
    PlanCommentsList list = CommentsListOf(window);
    Assert.True(list.IsEffectivelyVisible);
    Assert.Equal("Comments (2)", list.FindControl<TextBlock>(PlanCommentsList.HeadingName)!.Text);
    List<string?> texts = list.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text).ToList();
    Assert.Contains("Orders", texts);
    Assert.Contains("dana@example.com", texts);
    Assert.Contains("1 reply", texts);
    Assert.Contains("last: agent (agent@example.com)", texts);
    Assert.Equal(2, RowButtons(list).Count);
  }

  [AvaloniaFact]
  public async Task CollapsingTheChangeList_LeavesTheCommentsListShown()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem) = NewShop();
    openSystem.ListedThreads = new[] { ListedOn("t-1", "Orders", OrdersId) };
    MainWindow window = await OpenShop(viewModel);
    Settle(window, () => openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId)));
    PlanChangesPanel panel = PanelOf(window);
    ToggleButton collapse = panel.FindControl<ToggleButton>(PlanChangesPanel.CollapseButtonName)!;

    // When
    Settle(window, () => collapse.IsChecked = true);

    // Then
    PlanCommentsList list = CommentsListOf(window);
    Assert.False(panel.FindControl<TreeView>(PlanChangesPanel.ChangeTreeName)!.IsEffectivelyVisible);
    Assert.Single(RowButtons(list), button => button.IsEffectivelyVisible);
    TextBlock title = panel.FindControl<TextBlock>(PlanChangesPanel.PlanTitleName)!;
    double titleBottom = title.TranslatePoint(new Point(0, title.Bounds.Height), panel)!.Value.Y;
    double listTop = list.TranslatePoint(new Point(0, 0), panel)!.Value.Y;
    Assert.InRange(listTop - titleBottom, 0, 40);
    Assert.Equal("Expand", collapse.Content);
  }

  [AvaloniaFact]
  public async Task CollapsingTheCommentsList_HidesItsRowsAndLeavesTheChangeTreeShown()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem) = NewShop();
    openSystem.ListedThreads = new[] { ListedOn("t-1", "Orders", OrdersId) };
    MainWindow window = await OpenShop(viewModel);
    Settle(window, () => openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId)));
    PlanCommentsList list = CommentsListOf(window);
    ToggleButton collapse = list.FindControl<ToggleButton>(PlanCommentsList.CollapseButtonName)!;

    // When
    Settle(window, () => collapse.IsChecked = true);

    // Then
    Assert.True(list.FindControl<TextBlock>(PlanCommentsList.HeadingName)!.IsEffectivelyVisible);
    Assert.DoesNotContain(RowButtons(list), button => button.IsEffectivelyVisible);
    Assert.True(PanelOf(window).FindControl<TreeView>(PlanChangesPanel.ChangeTreeName)!.IsEffectivelyVisible);
    Assert.Equal("Expand", collapse.Content);
  }

  [AvaloniaFact]
  public async Task ClickingARow_GoesToTheCommentSelectsItsBoxesAndOpensOnlyThatThread()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem) = NewShop();
    ListedThreadDto first = ListedOn("t-1", "Orders", OrdersId);
    ListedThreadDto second = ListedOn("t-2", "Orders", OrdersId, Agent);
    openSystem.ListedThreads = new[] { first, second };
    MainWindow window = await OpenShop(viewModel);
    Settle(window, () => openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId)));
    Settle(window, () => openSystem.RaiseNotesChanged(first.Thread, second.Thread));
    Settle(window, () => viewModel.Map!.OpenComponent(OrdersId));
    Button secondRow = RowButtons(CommentsListOf(window))[1];

    // When
    Settle(window, () => secondRow.Command!.Execute(null));

    // Then
    MapLevelViewModel level = viewModel.Map!.Level;
    Assert.IsType<SystemLevelViewModel>(level);
    Assert.True(level.Selection.Contains("orders"));
    CommentThreadView shown = Assert.Single(CommentThreadTests.ThreadViewsOf(window));
    Assert.Equal("t-2", ((CommentThreadViewModel)shown.DataContext!).Id);
    CommentMarker marker = Assert.Single(CanvasOf(window).CommentMarkers);
    Assert.Equal(new[] { "t-2" }, level.Comments.ShownThreadIdsOf(marker.AnchorKey, marker.ThreadIds));
  }

  [AvaloniaFact]
  public async Task ClickingALineCommentRow_CentersOnTheLine()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem) = NewShop();
    ListedThreadDto onLine = ListedOnTheLine("t-1");
    openSystem.ListedThreads = new[] { onLine };
    MainWindow window = await OpenShop(viewModel);
    Settle(window, () => openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId)));
    Settle(window, () => openSystem.RaiseNotesChanged(onLine.Thread));
    MapCanvas canvas = CanvasOf(window);
    Settle(window, () => canvas.Viewport.CenterOn(new Point(5000, 5000), canvas.Bounds.Size));
    Button row = Assert.Single(RowButtons(CommentsListOf(window)));

    // When
    Settle(window, () => row.Command!.Execute(null));

    // Then
    Assert.Single(viewModel.Map!.Level.Selection.Lines);
    DrawnLine line = Assert.Single(canvas.DrawnLines);
    Point lineOnScreen = canvas.Viewport.ToScreenPoint(line.LabelSpot);
    Assert.Equal(canvas.Bounds.Width / 2, lineOnScreen.X, 1);
    Assert.Equal(canvas.Bounds.Height / 2, lineOnScreen.Y, 1);
  }

  private static List<Button> RowButtons(PlanCommentsList list)
  {
    return list.GetVisualDescendants()
      .OfType<Button>()
      .Where(button => button.Name == PlanCommentsList.RowButtonName)
      .ToList();
  }

  private static PlanChangesPanel PanelOf(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<PlanChangesPanel>(SystemMapView.PlanChangesName)!;
  }

  private static MapCanvas CanvasOf(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }

  private static PlanCommentsList CommentsListOf(MainWindow window)
  {
    return PanelOf(window).FindControl<PlanCommentsList>(PlanChangesPanel.CommentsListName)!;
  }

  // A comment by Dana on one component, shown on the system's level, with a reply when a replier is given.
  private static ListedThreadDto ListedOn(string threadId, string name, ItemId componentId, NoteAuthorDto? replier = null)
  {
    NoteTargetRef target = NoteTargetRef.ForItem(PlanItemRef.ForComponent(componentId));
    NoteDto comment = new NoteDto("n-" + threadId, "Why?", Dana, DateTimeOffset.UnixEpoch, null, false);
    List<NoteDto> replies = new List<NoteDto>();
    if (replier is NoteAuthorDto author)
    {
      replies.Add(new NoteDto("r-" + threadId, "Because.", author, DateTimeOffset.UnixEpoch, null, false));
    }

    ThreadDto thread = new ThreadDto(threadId, ThreadPlaceDto.OnItems(new[] { target }), comment, replies);
    NamedTargetDto named = new NamedTargetDto(target, name, null);
    ThreadViewRef showsIn = new ThreadViewRef(PlanItemRef.ForSystem(ShopId));
    return new ListedThreadDto(thread, new[] { named }, null, showsIn);
  }

  // A comment by Dana on the line from Orders to Billing, shown on the system's level.
  private static ListedThreadDto ListedOnTheLine(string threadId)
  {
    PlanItemRef orders = PlanItemRef.ForComponent(OrdersId);
    PlanItemRef billing = PlanItemRef.ForComponent(BillingId);
    NoteTargetRef target = NoteTargetRef.ForLine(new NoteLineRef(orders, billing, ReferencesId));
    NoteDto comment = new NoteDto("n-" + threadId, "Why?", Dana, DateTimeOffset.UnixEpoch, null, false);
    ThreadDto thread = new ThreadDto(threadId, ThreadPlaceDto.OnItems(new[] { target }), comment, Array.Empty<NoteDto>());
    NamedTargetDto named = new NamedTargetDto(target, "Orders", "Billing");
    ThreadViewRef showsIn = new ThreadViewRef(PlanItemRef.ForSystem(ShopId));
    return new ListedThreadDto(thread, new[] { named }, null, showsIn);
  }

  private static (MainWindowViewModel ViewModel, FakeOpenSystem OpenSystem) NewShop()
  {
    string folderPath = Path.GetFullPath("/systems/shop");
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, folderPath, false);
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.AddComponent(BillingId, "Billing", null);
    CodeBoxRef ordersBox = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(OrdersId));
    CodeBoxRef billingBox = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(BillingId));
    CodeBoxDto[] boxes =
    {
      new CodeBoxDto(ordersBox, "Orders", "«component»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false),
      new CodeBoxDto(billingBox, "Billing", "«component»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false),
    };
    CodeLineDto[] lines = { new CodeLineDto(ordersBox, billingBox, "references code in", 1, null, IsRollUp: true) };
    openSystem.ScriptCodeMap(CodeScopeRef.ForSystem(), new CodeMapDto(boxes, lines, Array.Empty<CodeCrumbDto>()));
    openSystem.IntegrationPatterns = openSystem.IntegrationPatterns.Append(new IntegrationPatternDto(ReferencesId, "references code in")).ToList();
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(PlanId), null));

    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutSystem(folderPath, openSystem);
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerSystemFileToOpen(folderPath);
    MainWindowViewModel viewModel = new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
    return (viewModel, openSystem);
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
