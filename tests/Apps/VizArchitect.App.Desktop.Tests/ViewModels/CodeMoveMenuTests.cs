using CommunityToolkit.Mvvm.Input;
using System.Globalization;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class CodeMoveMenuTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(OrdersId, ApiId);
  private static readonly CodeScopeRef ApiScope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(Api));
  private static readonly MapPlace ApiPlace = MapPlace.ForCode(ApiScope);
  private static readonly CodeBoxRef Order = CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Shop.Order"));
  private static readonly CodeBoxRef Billing = CodeBoxRef.ForNode(Api, CodeKey.Parse("N:Billing"));
  private static readonly CodeBoxRef Cart = CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Shop.Cart"));

  [Fact]
  public void ItemsFor_UnderAPlan_HasCutEnabled()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrder();
    openSystem.StartPlan(ItemId.Parse("move-code"), "Move code", null, Array.Empty<string>());
    CodeMoveMenu menu = NewMenu(openSystem, null);

    // When
    IReadOnlyList<MapMenuItemViewModel> items = menu.ItemsFor(OrderBox(openSystem));

    // Then
    MapMenuItemViewModel cut = Assert.Single(items, item => item.Header == MapText.Cut);
    Assert.True(cut.Command.CanExecute(null));
  }

  [Fact]
  public void ItemsFor_WithNoPlanOpen_HasCutGrayedOut()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrder();
    CodeMoveMenu menu = NewMenu(openSystem, null);

    // When
    IReadOnlyList<MapMenuItemViewModel> items = menu.ItemsFor(OrderBox(openSystem));

    // Then
    MapMenuItemViewModel cut = Assert.Single(items, item => item.Header == MapText.Cut);
    Assert.False(cut.Command.CanExecute(null));
  }

  [Fact]
  public void Cut_SetsTheMapsCutItem()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrder();
    openSystem.StartPlan(ItemId.Parse("move-code"), "Move code", null, Array.Empty<string>());
    List<(CodeBoxRef Node, string Name)> cuts = new List<(CodeBoxRef Node, string Name)>();
    CodeMoveMenu menu = new CodeMoveMenu(openSystem, new ScriptedDialogService(), new MapActivity(new InlineBackgroundRunner()), () => null, (node, name) => cuts.Add((node, name)), () => { });

    // When
    menu.Cut(OrderBox(openSystem));

    // Then
    Assert.Equal(new[] { (Order, "Order") }, cuts);
  }

  [Fact]
  public void Paste_IsGrayedOutUntilTargetsAllowThatBox()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrder();
    openSystem.StartPlan(ItemId.Parse("move-code"), "Move code", null, Array.Empty<string>());
    MapBoxViewModel billing = BillingBox(openSystem);
    CodeCut checking = new CodeCut(Order, "Order", null);
    CodeCut allowed = checking with { Targets = TargetsWith(Billing, null) };
    CodeCut refused = checking with { Targets = TargetsWith(Billing, "There's already a class named \"Order\" there.") };

    // When
    bool canPasteWhileChecking = PasteItemOf(NewMenu(openSystem, checking), billing).Command.CanExecute(null);
    bool canPasteWhereAllowed = PasteItemOf(NewMenu(openSystem, allowed), billing).Command.CanExecute(null);
    bool canPasteWhereRefused = PasteItemOf(NewMenu(openSystem, refused), billing).Command.CanExecute(null);
    bool canPasteWithNothingCut = PasteItemOf(NewMenu(openSystem, null), billing).Command.CanExecute(null);

    // Then
    Assert.False(canPasteWhileChecking);
    Assert.True(canPasteWhereAllowed);
    Assert.False(canPasteWhereRefused);
    Assert.False(canPasteWithNothingCut);
  }

  [Fact]
  public void Paste_TargetIsTheSelectedBoxElseTheLevelsScope()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrder();
    MapBoxViewModel billing = BillingBox(openSystem);

    // When
    CodeBoxRef? intoSelected = CodeMoveMenu.TargetOf(billing, ApiScope);
    CodeBoxRef? intoScope = CodeMoveMenu.TargetOf(null, ApiScope);

    // Then
    Assert.Equal(Billing, intoSelected);
    Assert.Equal(CodeBoxRef.ForOwner(Api), intoScope);
  }

  [Fact]
  public async Task CtrlV_OnARefusedTarget_ShowsTheReasonAsAnError()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrder();
    openSystem.StartPlan(ItemId.Parse("move-code"), "Move code", null, Array.Empty<string>());
    string reason = "There's already a class named \"Order\" there.";
    CodeCut cut = new CodeCut(Order, "Order", TargetsWith(Billing, reason));
    ScriptedDialogService dialogs = new ScriptedDialogService();
    CodeMoveMenu menu = new CodeMoveMenu(openSystem, dialogs, new MapActivity(new InlineBackgroundRunner()), () => cut, (node, name) => { }, () => { });

    // When
    await menu.Paste(Billing);

    // Then
    Assert.Equal(new[] { reason }, dialogs.ErrorsShown);
    Assert.Empty(openSystem.PlanWrites);
  }

  [Fact]
  public async Task Paste_ChecksInTheBackgroundThenCallsMoveCodeNode()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrder();
    openSystem.StartPlan(ItemId.Parse("move-code"), "Move code", null, Array.Empty<string>());
    CodeCut cut = new CodeCut(Order, "Order", TargetsWith(Billing, null));
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    CodeMoveMenu menu = new CodeMoveMenu(openSystem, new ScriptedDialogService(), new MapActivity(runner), () => cut, (node, name) => { }, () => { });

    // When
    Task paste = menu.Paste(Billing);
    bool isMovedBeforeTheCheck = openSystem.PlanWrites.Count > 0;
    runner.FinishWork();
    runner.EndDelays();
    await paste;

    // Then
    Assert.False(isMovedBeforeTheCheck);
    Assert.Equal(new[] { (Order, Billing) }, openSystem.MoveChecks);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.MoveCodeNode), write.Method);
    Assert.Equal(new object?[] { Order, Billing, false }, write.Arguments);
  }

  [Fact]
  public async Task Paste_WithLinksLeftUnused_AsksOncePerLink_YesRemovesThem()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrder();
    openSystem.StartPlan(ItemId.Parse("move-code"), "Move code", null, Array.Empty<string>());
    CodeMoveLinkDto webToApi = UnusedLink("web", "Web", "Orders API");
    CodeMoveLinkDto payToApi = UnusedLink("pay", "Pay", "Orders API");
    openSystem.ScriptMoveCheck(Billing, new CodeMoveCheckDto(null, "Orders API", Array.Empty<CodeMoveLinkDto>(), new[] { webToApi, payToApi }));
    CodeCut cut = new CodeCut(Order, "Order", TargetsWith(Billing, null));
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(false);
    dialogs.AnswerConfirm(true);
    InlineBackgroundRunner runner = new InlineBackgroundRunner();
    CodeMoveMenu menu = new CodeMoveMenu(openSystem, dialogs, new MapActivity(runner), () => cut, (node, name) => { }, () => { });

    // When
    Task paste = menu.Paste(Billing);
    runner.EndDelays();
    await paste;

    // Then
    string[] questions =
    {
      string.Format(CultureInfo.CurrentCulture, DialogText.RemoveUnusedReferenceQuestionFormat, "Web", "Orders API"),
      string.Format(CultureInfo.CurrentCulture, DialogText.RemoveUnusedReferenceQuestionFormat, "Pay", "Orders API"),
    };
    Assert.Equal(questions, dialogs.ConfirmQuestionsAsked);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(new object?[] { Order, Billing, true }, write.Arguments);
  }

  [Fact]
  public async Task Paste_WhenMoveCodeNodeRefuses_ShowsTheError()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrder();
    openSystem.StartPlan(ItemId.Parse("move-code"), "Move code", null, Array.Empty<string>());
    CodeCut cut = new CodeCut(Order, "Order", TargetsWith(Billing, null));
    ScriptedDialogService dialogs = new ScriptedDialogService();
    bool isCleared = false;
    InlineBackgroundRunner runner = new InlineBackgroundRunner();
    CodeMoveMenu menu = new CodeMoveMenu(openSystem, dialogs, new MapActivity(runner), () => cut, (node, name) => { }, () => isCleared = true);
    openSystem.FailNextWith("This would make a loop: Pay → Orders API → Pay.");

    // When
    Task paste = menu.Paste(Billing);
    runner.EndDelays();
    await paste;

    // Then
    Assert.Equal(new[] { "This would make a loop: Pay → Orders API → Pay." }, dialogs.ErrorsShown);
    Assert.False(isCleared);
  }

  [Fact]
  public async Task Paste_ClearsTheCut()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrder();
    openSystem.StartPlan(ItemId.Parse("move-code"), "Move code", null, Array.Empty<string>());
    CodeCut cut = new CodeCut(Order, "Order", TargetsWith(Billing, null));
    bool isCleared = false;
    InlineBackgroundRunner runner = new InlineBackgroundRunner();
    CodeMoveMenu menu = new CodeMoveMenu(openSystem, new ScriptedDialogService(), new MapActivity(runner), () => cut, (node, name) => { }, () => isCleared = true);

    // When
    Task paste = menu.Paste(Billing);
    runner.EndDelays();
    await paste;

    // Then
    Assert.True(isCleared);
  }

  [Fact]
  public async Task PasteCommand_IntoAClosedBox_MovesItAndOpensTheBox()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrder();
    openSystem.StartPlan(ItemId.Parse("move-code"), "Move code", null, Array.Empty<string>());
    InlineBackgroundRunner runner = new InlineBackgroundRunner();
    CodeLevelViewModel level = LevelWithMoves(openSystem, new ScriptedDialogService(), runner, new CodeCut(Order, "Order", null));
    level.Selection.Replace(level.Boxes.Single(box => box.Name == "Billing"));

    // When
    await level.PasteCommand.ExecuteAsync(null);

    // Then
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(new object?[] { Order, Billing, false }, write.Arguments);
    Assert.Contains(Billing, openSystem.CodeMapRequests[^1].Expanded);
  }

  [Fact]
  public async Task PasteMenuItem_IntoAClosedBox_MovesItAndOpensTheBox()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrder();
    openSystem.StartPlan(ItemId.Parse("move-code"), "Move code", null, Array.Empty<string>());
    InlineBackgroundRunner runner = new InlineBackgroundRunner();
    CodeLevelViewModel level = LevelWithMoves(openSystem, new ScriptedDialogService(), runner, new CodeCut(Order, "Order", TargetsWith(Billing, null)));
    level.Selection.Replace(level.Boxes.Single(box => box.Name == "Billing"));
    MapMenuItemViewModel paste = level.BoxMenuItems.Single(item => item.Header == MapText.Paste);

    // When
    await ((IAsyncRelayCommand)paste.Command).ExecuteAsync(null);

    // Then
    Assert.Single(openSystem.PlanWrites);
    Assert.Contains(Billing, openSystem.CodeMapRequests[^1].Expanded);
  }

  [Fact]
  public async Task DropCodeItems_UnderAPlan_MovesItIntoTheBoxAndOpensIt()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrder();
    openSystem.StartPlan(ItemId.Parse("move-code"), "Move code", null, Array.Empty<string>());
    InlineBackgroundRunner runner = new InlineBackgroundRunner();
    CodeLevelViewModel level = LevelWithMoves(openSystem, new ScriptedDialogService(), runner);
    MapBoxViewModel order = level.Boxes.Single(box => box.Name == "Order");
    MapBoxViewModel billing = level.Boxes.Single(box => box.Name == "Billing");

    // When
    Task drop = level.DropCodeItems(new[] { order.Key }, billing.Key);
    runner.EndDelays();
    await drop;

    // Then
    Assert.Equal(new[] { (Order, Billing) }, openSystem.MoveChecks);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(new object?[] { Order, Billing, false }, write.Arguments);
    Assert.Contains(Billing, openSystem.CodeMapRequests[^1].Expanded);
  }

  [Fact]
  public async Task DropCodeItems_WithNoPlanOpen_ChangesNothing()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrder();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    CodeLevelViewModel level = LevelWithMoves(openSystem, dialogs, new InlineBackgroundRunner());
    MapBoxViewModel order = level.Boxes.Single(box => box.Name == "Order");
    MapBoxViewModel billing = level.Boxes.Single(box => box.Name == "Billing");

    // When
    await level.DropCodeItems(new[] { order.Key }, billing.Key);

    // Then
    Assert.Empty(openSystem.MoveChecks);
    Assert.Empty(openSystem.PlanWrites);
    Assert.Empty(dialogs.ErrorsShown);
  }

  [Fact]
  public async Task DropCodeItems_WhereRefused_ShowsTheReason()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrder();
    openSystem.StartPlan(ItemId.Parse("move-code"), "Move code", null, Array.Empty<string>());
    string reason = "There's already a class named \"Order\" there.";
    openSystem.ScriptMoveCheck(Billing, new CodeMoveCheckDto(reason, "Orders API", Array.Empty<CodeMoveLinkDto>(), Array.Empty<CodeMoveLinkDto>()));
    ScriptedDialogService dialogs = new ScriptedDialogService();
    CodeLevelViewModel level = LevelWithMoves(openSystem, dialogs, new InlineBackgroundRunner());
    MapBoxViewModel order = level.Boxes.Single(box => box.Name == "Order");
    MapBoxViewModel billing = level.Boxes.Single(box => box.Name == "Billing");

    // When
    await level.DropCodeItems(new[] { order.Key }, billing.Key);

    // Then
    Assert.Equal(new[] { reason }, dialogs.ErrorsShown);
    Assert.Empty(openSystem.PlanWrites);
  }

  [Fact]
  public async Task DropCodeItems_SeveralUnderAPlan_MovesEachIntoTheBox()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrderAndCart();
    openSystem.StartPlan(ItemId.Parse("move-code"), "Move code", null, Array.Empty<string>());
    InlineBackgroundRunner runner = new InlineBackgroundRunner();
    CodeLevelViewModel level = LevelWithMoves(openSystem, new ScriptedDialogService(), runner);
    MapBoxViewModel order = level.Boxes.Single(box => box.Name == "Order");
    MapBoxViewModel cart = level.Boxes.Single(box => box.Name == "Cart");
    MapBoxViewModel billing = level.Boxes.Single(box => box.Name == "Billing");

    // When
    Task drop = level.DropCodeItems(new[] { order.Key, cart.Key }, billing.Key);
    runner.EndDelays();
    await drop;

    // Then
    IEnumerable<object?[]> moves = openSystem.PlanWrites.Select(write => write.Arguments.ToArray());
    Assert.Equal(new[] { new object?[] { Order, Billing, false }, new object?[] { Cart, Billing, false } }, moves);
  }

  [Fact]
  public async Task DropCodeItems_WhereOneIsRefused_MovesNoneAndShowsTheReason()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrderAndCart();
    openSystem.StartPlan(ItemId.Parse("move-code"), "Move code", null, Array.Empty<string>());
    string reason = "There's already a class named \"Cart\" there.";
    openSystem.ScriptMoveCheck(Cart, Billing, new CodeMoveCheckDto(reason, "Orders API", Array.Empty<CodeMoveLinkDto>(), Array.Empty<CodeMoveLinkDto>()));
    ScriptedDialogService dialogs = new ScriptedDialogService();
    InlineBackgroundRunner runner = new InlineBackgroundRunner();
    CodeLevelViewModel level = LevelWithMoves(openSystem, dialogs, runner);
    MapBoxViewModel order = level.Boxes.Single(box => box.Name == "Order");
    MapBoxViewModel cart = level.Boxes.Single(box => box.Name == "Cart");
    MapBoxViewModel billing = level.Boxes.Single(box => box.Name == "Billing");

    // When
    Task drop = level.DropCodeItems(new[] { order.Key, cart.Key }, billing.Key);
    runner.EndDelays();
    await drop;

    // Then
    Assert.Equal(new[] { reason }, dialogs.ErrorsShown);
    Assert.Empty(openSystem.PlanWrites);
  }

  [Fact]
  public async Task CutInOneWindow_MarksIsCutInOtherWindowsLevels()
  {
    // Given
    (SystemMapViewModel first, SystemMapViewModel second) = await TwoWindowsUnderAPlan();
    MapLevelViewModel secondsApiLevel = second.LevelFor(ApiPlace);

    // When
    first.CutCode(Order, "Order");

    // Then
    Assert.Equal(Order, second.Cut?.Node);
    Assert.Equal(Order, secondsApiLevel.CutNode);
    MapLevelViewModel firstsApiLevel = first.LevelFor(ApiPlace);
    Assert.Equal(Order, firstsApiLevel.CutNode);
  }

  [Fact]
  public async Task PasteInOtherWindow_CanPasteTheCutItem()
  {
    // Given
    (SystemMapViewModel first, SystemMapViewModel second) = await TwoWindowsUnderAPlan();
    bool couldPasteBefore = second.PasteCutCommand.CanExecute(null);

    // When
    first.CutCode(Order, "Order");

    // Then
    Assert.False(couldPasteBefore);
    Assert.True(second.PasteCutCommand.CanExecute(null));
    Assert.True(second.ClearCutCommand.CanExecute(null));
  }

  [Fact]
  public async Task EscInAnyWindow_ClearsCutEverywhere()
  {
    // Given
    (SystemMapViewModel first, SystemMapViewModel second) = await TwoWindowsUnderAPlan();
    MapLevelViewModel firstsApiLevel = first.LevelFor(ApiPlace);
    first.CutCode(Order, "Order");

    // When
    second.ClearCutCommand.Execute(null);

    // Then
    Assert.Null(first.Cut);
    Assert.Null(firstsApiLevel.CutNode);
    Assert.False(first.PasteCutCommand.CanExecute(null));
  }

  [Fact]
  public async Task ClosePlan_ClearsTheCutInEveryWindow()
  {
    // Given
    (SystemMapViewModel first, SystemMapViewModel second) = await TwoWindowsUnderAPlan();
    first.CutCode(Order, "Order");

    // When
    ((FakeOpenSystem)first.OpenSystem).ClosePlan();

    // Then
    Assert.Null(first.Cut);
    Assert.Null(second.Cut);
  }

  private static async Task<(SystemMapViewModel First, SystemMapViewModel Second)> TwoWindowsUnderAPlan()
  {
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel session = AppSessionViewModelTests.NewViewModel(dialogs);
    await AppSessionViewModelTests.CreateSystem(session, dialogs);

    FakeOpenSystem openSystem = (FakeOpenSystem)session.Primary.Map!.OpenSystem;
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.AddBuildUnit(OrdersId, ApiId, "Orders API", null, null, null);

    ItemId planId = ItemId.Parse("move-code");
    openSystem.StartPlan(planId, "Move code", null, Array.Empty<string>());

    session.OpenWindow(session.Primary, MapPlace.SystemLevel);
    MainWindowViewModel second = session.Windows[^1];

    return (session.Primary.Map, second.Map!);
  }

  private static CodeLevelViewModel LevelWithMoves(FakeOpenSystem openSystem, ScriptedDialogService dialogs, InlineBackgroundRunner runner, CodeCut? cut = null)
  {
    MapActivity activity = new MapActivity(runner);
    CodeMoveMenu menu = new CodeMoveMenu(openSystem, dialogs, activity, () => cut, (node, name) => { }, () => { });
    return new CodeLevelViewModel(openSystem, ApiScope, dialogs, opened => { }, refs => Task.CompletedTask, () => CodeShowOptions.Default, NoCodeEditor.Open, activity, null, menu);
  }

  [Fact]
  public void Move_WhileTheMoveIsChecked_ShowsTheLoadingBarAtOnce()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrder();
    openSystem.StartPlan(ItemId.Parse("move-code"), "Move code", null, Array.Empty<string>());
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    MapActivity activity = new MapActivity(runner);
    CodeMoveMenu menu = new CodeMoveMenu(openSystem, new ScriptedDialogService(), activity, () => null, (node, name) => { }, () => { });

    // When
    _ = menu.Move(Order, Billing);

    // Then
    Assert.Equal(1, runner.HeldCount);
    Assert.True(activity.IsBarShown);
  }

  [Fact]
  public async Task Move_WhileMoving_ShowsTheLoadingBarAndMovesInTheBackground()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrder();
    openSystem.StartPlan(ItemId.Parse("move-code"), "Move code", null, Array.Empty<string>());
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    MapActivity activity = new MapActivity(runner);
    CodeMoveMenu menu = new CodeMoveMenu(openSystem, new ScriptedDialogService(), activity, () => null, (node, name) => { }, () => { });

    // When
    Task move = menu.Move(Order, Billing);
    runner.FinishWorkAt(0);
    bool isBarShownWhileMoving = activity.IsBarShown;
    bool isMovedOnTheUiThread = openSystem.PlanWrites.Count > 0;
    runner.FinishWork();
    await move;

    // Then
    Assert.True(isBarShownWhileMoving);
    Assert.False(isMovedOnTheUiThread);
    Assert.Single(openSystem.PlanWrites);
    Assert.False(activity.IsBarShown);
  }


  private static CodeMoveMenu NewMenu(FakeOpenSystem openSystem, CodeCut? cut)
  {
    return new CodeMoveMenu(openSystem, new ScriptedDialogService(), new MapActivity(new InlineBackgroundRunner()), () => cut, (node, name) => { }, () => { });
  }

  private static MapMenuItemViewModel PasteItemOf(CodeMoveMenu menu, MapBoxViewModel box)
  {
    return Assert.Single(menu.ItemsFor(box), item => item.Header == MapText.Paste);
  }

  private static CodeMoveTargetsDto TargetsWith(CodeBoxRef target, string? refusedReason)
  {
    return new CodeMoveTargetsDto(new Dictionary<CodeBoxRef, string?> { [target] = refusedReason });
  }

  private static CodeMoveLinkDto UnusedLink(string sourceId, string sourceName, string targetName)
  {
    LinkEndRef source = LinkEndRef.ForBuildUnit(OrdersId, ItemId.Parse(sourceId));
    LinkEndRef target = LinkEndRef.ForBuildUnit(OrdersId, ApiId);
    IntegrationRef link = new IntegrationRef(source, ItemId.Parse("source-reference"), target, ItemId.Parse("source-code"), ItemId.Parse("package-reference"));
    return new CodeMoveLinkDto(new IntegrationDto(link, "package reference", false), sourceName, targetName);
  }

  private static MapBoxViewModel BillingBox(FakeOpenSystem openSystem)
  {
    CodeLevelViewModel level = CodeLevelViewModelTests.NewLevel(openSystem, ApiScope);
    return level.Boxes.Single(box => box.Name == "Billing");
  }

  private static FakeOpenSystem OpenSystemWithOrder()
  {
    FakeOpenSystem openSystem = CodeLevelViewModelTests.OpenSystemWithApi(hasCode: true);
    CodeBoxDto order = CodeLevelViewModelTests.Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type);
    CodeBoxDto billing = CodeLevelViewModelTests.Box("N:Billing", "Billing", "«namespace»", CodeNodeKind.Namespace);
    openSystem.ScriptCodeMap(ApiScope, CodeLevelViewModelTests.MapOf(order, billing));
    return openSystem;
  }

  private static FakeOpenSystem OpenSystemWithOrderAndCart()
  {
    FakeOpenSystem openSystem = CodeLevelViewModelTests.OpenSystemWithApi(hasCode: true);
    CodeBoxDto order = CodeLevelViewModelTests.Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type);
    CodeBoxDto cart = CodeLevelViewModelTests.Box("T:Shop.Cart", "Cart", "«class»", CodeNodeKind.Type);
    CodeBoxDto billing = CodeLevelViewModelTests.Box("N:Billing", "Billing", "«namespace»", CodeNodeKind.Namespace);
    openSystem.ScriptCodeMap(ApiScope, CodeLevelViewModelTests.MapOf(order, cart, billing));
    return openSystem;
  }

  private static MapBoxViewModel OrderBox(FakeOpenSystem openSystem)
  {
    CodeLevelViewModel level = CodeLevelViewModelTests.NewLevel(openSystem, ApiScope);
    return level.Boxes.Single(box => box.Name == "Order");
  }

  [Fact]
  public async Task Move_ThatWouldTakeTheItemOutOfItsRegion_AsksFirstAndCancelMovesNothing()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrder();
    openSystem.StartPlan(ItemId.Parse("move-code"), "Move code", null, Array.Empty<string>());
    openSystem.PlacementsDropped = new[] { new PlacementDto(Order, "Order", "«class»", ItemId.Parse("domain"), "Domain", true) };
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(false);
    CodeMoveMenu menu = new CodeMoveMenu(openSystem, dialogs, new MapActivity(new InlineBackgroundRunner()), () => null, (node, name) => { }, () => { });

    // When
    bool isMoved = await menu.Move(Order, Billing);

    // Then
    Assert.False(isMoved);
    Assert.Contains("Order, in Domain", Assert.Single(dialogs.ConfirmQuestionsAsked));
    Assert.Empty(openSystem.PlanWrites);
  }
}
