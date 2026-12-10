using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class CommentThreadsViewModelTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId BillingId = ItemId.Parse("billing");
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");
  private static readonly PlanItemRef Orders = PlanItemRef.ForComponent(OrdersId);
  private static readonly PlanItemRef Billing = PlanItemRef.ForComponent(BillingId);
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("api"));
  private static readonly CodeBoxRef Place = CodeBoxRef.ForNode(Api, CodeKey.Parse("M:Shop.Service.Place"));
  private static readonly CodeBoxRef Save = CodeBoxRef.ForNode(Api, CodeKey.Parse("M:Shop.Store.Save"));

  [Fact]
  public async Task Reload_MatchesTargetsToDrawnBoxAndLineKeys()
  {
    // Given
    MapLineViewModel line = new MapLineViewModel(null, "component:orders", "component:billing", "calls");
    NoteTargetRef onLine = NoteTargetRef.ForLine(new NoteLineRef(Orders, Billing, ItemId.Parse("calls")));
    Fixture fixture = new Fixture(new[] { ComponentBox(OrdersId), ComponentBox(BillingId) }, new[] { line });
    fixture.Hold(ThreadOn("t-1", NoteTargetRef.ForItem(Orders), onLine));

    // When
    await fixture.Comments.Reload();

    // Then
    ThreadMatch match = Assert.Single(fixture.Comments.Threads);
    Assert.Equal(new[] { fixture.Boxes[0].Key }, match.BoxKeys);
    Assert.Same(line, Assert.Single(match.Lines));
  }

  [Fact]
  public async Task Reload_DropsTargetsNotDrawn()
  {
    // Given
    Fixture fixture = new Fixture(new[] { ComponentBox(OrdersId) }, Array.Empty<MapLineViewModel>());
    fixture.Hold(
      ThreadOn("t-1", NoteTargetRef.ForItem(Orders), NoteTargetRef.ForItem(Billing)),
      ThreadOn("t-2", NoteTargetRef.ForItem(Billing)));

    // When
    await fixture.Comments.Reload();

    // Then
    ThreadMatch match = Assert.Single(fixture.Comments.Threads);
    Assert.Equal("t-1", match.Thread.Id);
    Assert.Equal(new[] { fixture.Boxes[0].Key }, match.BoxKeys);
  }

  [Fact]
  public async Task Reload_MemberUsedTwice_MatchesTheFirstCopyOnly()
  {
    // Given
    MapBoxViewModel first = MapBoxViewModel.ForFlowNode(FlowNode("0.0", Save));
    MapBoxViewModel second = MapBoxViewModel.ForFlowNode(FlowNode("0.1", Save));
    Fixture fixture = new Fixture(new[] { first, second }, Array.Empty<MapLineViewModel>());
    fixture.Hold(ThreadOn("t-1", NoteTargetRef.ForItem(PlanItemRef.ForBox(ItemKind.Member, Save))));

    // When
    await fixture.Comments.Reload();

    // Then
    Assert.Equal(new[] { first.Key }, Assert.Single(fixture.Comments.Threads).BoxKeys);
  }

  [Fact]
  public async Task Reload_ALinksThreadDoesNotShowOnTheRolledUpLine()
  {
    // Given
    MapLineViewModel rolledUp = new MapLineViewModel(null, "component:orders", "component:billing", "references code in", 3, isRollUp: true);
    CodeBoxRef run = CodeBoxRef.ForNode(Api, CodeKey.Parse("M:Shop.Run"));
    NoteLineRef link = new NoteLineRef(PlanItemRef.ForBox(ItemKind.Member, run), Billing, ItemId.Parse("calls"));
    Fixture fixture = new Fixture(new[] { ComponentBox(OrdersId), ComponentBox(BillingId) }, new[] { rolledUp });
    fixture.Hold(ThreadOn("t-1", NoteTargetRef.ForLine(link)));

    // When
    await fixture.Comments.Reload();

    // Then
    Assert.Empty(fixture.Comments.Threads);
  }

  [Fact]
  public async Task Reload_InsideThreads_GoToInside()
  {
    // Given
    Fixture fixture = new Fixture(new[] { ComponentBox(OrdersId) }, Array.Empty<MapLineViewModel>());
    NoteDto comment = Note("n-1");
    fixture.Hold(new ThreadDto("t-1", ThreadPlaceDto.InsideOf(PlanItemRef.ForSystem(ItemId.Parse("shop"))), comment, Array.Empty<NoteDto>()));

    // When
    await fixture.Comments.Reload();

    // Then
    Assert.Empty(fixture.Comments.Threads);
    Assert.Equal("t-1", Assert.Single(fixture.Comments.Inside).Id);
  }

  [Fact]
  public void Toggle_OpensThenCloses()
  {
    // Given
    Fixture fixture = new Fixture(Array.Empty<MapBoxViewModel>(), Array.Empty<MapLineViewModel>());

    // When
    fixture.Comments.Toggle("orders", Array.Empty<string>());
    bool wasOpen = fixture.Comments.OpenAnchors.Contains("orders");
    fixture.Comments.Toggle("orders", Array.Empty<string>());

    // Then
    Assert.True(wasOpen);
    Assert.Empty(fixture.Comments.OpenAnchors);
  }

  [Fact]
  public void Toggle_SeveralCanBeOpen()
  {
    // Given
    Fixture fixture = new Fixture(Array.Empty<MapBoxViewModel>(), Array.Empty<MapLineViewModel>());

    // When
    fixture.Comments.Toggle("orders", Array.Empty<string>());
    fixture.Comments.Toggle("billing", Array.Empty<string>());

    // Then
    Assert.Equal(new[] { "billing", "orders" }, fixture.Comments.OpenAnchors.Order());
  }

  [Fact]
  public async Task Reload_KeepsOpenThreadsOpen()
  {
    // Given
    Fixture fixture = new Fixture(new[] { ComponentBox(OrdersId) }, Array.Empty<MapLineViewModel>());
    fixture.Hold(ThreadOn("t-1", NoteTargetRef.ForItem(Orders)));
    await fixture.Comments.Reload();
    fixture.Comments.Toggle("orders", Array.Empty<string>());

    // When
    await fixture.Comments.Reload();

    // Then
    Assert.Contains("orders", fixture.Comments.OpenAnchors);
  }

  [Fact]
  public async Task PlanClosed_ClearsEverything()
  {
    // Given
    Fixture fixture = new Fixture(new[] { ComponentBox(OrdersId) }, Array.Empty<MapLineViewModel>());
    fixture.Hold(ThreadOn("t-1", NoteTargetRef.ForItem(Orders)));
    await fixture.Comments.Reload();
    fixture.Comments.Toggle("orders", Array.Empty<string>());

    // When
    fixture.OpenSystem.ClosePlan();
    await fixture.Comments.Reload();

    // Then
    Assert.Empty(fixture.Comments.Threads);
    Assert.Empty(fixture.Comments.Inside);
    Assert.Empty(fixture.Comments.OpenAnchors);
  }

  [Fact]
  public async Task OpenAlone_AddsTheThreadToOpenThreadIds()
  {
    // Given
    Fixture fixture = new Fixture(new[] { ComponentBox(OrdersId) }, Array.Empty<MapLineViewModel>());
    fixture.Hold(ThreadOn("t-1", NoteTargetRef.ForItem(Orders)), ThreadOn("t-2", NoteTargetRef.ForItem(Orders)));
    await fixture.Comments.Reload();

    // When
    fixture.Comments.OpenAlone("t-2");

    // Then
    Assert.Equal(new[] { "t-2" }, fixture.Comments.OpenThreadIds);
    Assert.Empty(fixture.Comments.OpenAnchors);
  }

  [Fact]
  public async Task Toggle_AMarkerWithAThreadOpenAlone_ClosesIt()
  {
    // Given
    Fixture fixture = new Fixture(new[] { ComponentBox(OrdersId) }, Array.Empty<MapLineViewModel>());
    fixture.Hold(ThreadOn("t-1", NoteTargetRef.ForItem(Orders)), ThreadOn("t-2", NoteTargetRef.ForItem(Orders)));
    await fixture.Comments.Reload();
    fixture.Comments.OpenAlone("t-2");

    // When
    fixture.Comments.Toggle("orders", new[] { "t-1", "t-2" });

    // Then
    Assert.Empty(fixture.Comments.OpenThreadIds);
    Assert.Empty(fixture.Comments.OpenAnchors);
  }

  [Fact]
  public void Toggle_AClosedMarker_OpensAllItsThreads()
  {
    // Given
    Fixture fixture = new Fixture(Array.Empty<MapBoxViewModel>(), Array.Empty<MapLineViewModel>());

    // When
    fixture.Comments.Toggle("orders", new[] { "t-1", "t-2" });

    // Then
    Assert.Equal(new[] { "orders" }, fixture.Comments.OpenAnchors);
    Assert.Empty(fixture.Comments.OpenThreadIds);
  }

  [Fact]
  public async Task Rematch_DropsOpenAloneThreadsNoLongerShown()
  {
    // Given
    Fixture fixture = new Fixture(new[] { ComponentBox(OrdersId) }, Array.Empty<MapLineViewModel>());
    fixture.Hold(ThreadOn("t-1", NoteTargetRef.ForItem(Orders)), ThreadOn("t-2", NoteTargetRef.ForItem(Orders)));
    await fixture.Comments.Reload();
    fixture.Comments.OpenAlone("t-2");

    // When
    fixture.Hold(ThreadOn("t-1", NoteTargetRef.ForItem(Orders)));
    await fixture.Comments.Reload();

    // Then
    Assert.Empty(fixture.Comments.OpenThreadIds);
  }

  [Fact]
  public async Task Reveal_BeforeTheThreadIsMatched_OpensItAloneAndRaisesThreadRevealedAfterTheNextRematch()
  {
    // Given
    Fixture fixture = new Fixture(new[] { ComponentBox(OrdersId) }, Array.Empty<MapLineViewModel>());
    List<ThreadMatch?> revealed = new List<ThreadMatch?>();
    fixture.Comments.ThreadRevealed += (sender, match) => revealed.Add(match);
    fixture.Comments.Reveal("t-1");
    bool wasOpenBeforeMatching = fixture.Comments.OpenThreadIds.Count > 0;

    // When
    fixture.Hold(ThreadOn("t-1", NoteTargetRef.ForItem(Orders)));
    await fixture.Comments.Reload();

    // Then
    Assert.False(wasOpenBeforeMatching);
    Assert.Equal(new[] { "t-1" }, fixture.Comments.OpenThreadIds);
    Assert.Equal("t-1", Assert.Single(revealed)!.Thread.Id);
  }

  [Fact]
  public async Task Reveal_AnAlreadyMatchedThread_OpensItAloneAndRaisesThreadRevealedAtOnce()
  {
    // Given
    Fixture fixture = new Fixture(new[] { ComponentBox(OrdersId) }, Array.Empty<MapLineViewModel>());
    fixture.Hold(ThreadOn("t-1", NoteTargetRef.ForItem(Orders)));
    await fixture.Comments.Reload();
    List<ThreadMatch?> revealed = new List<ThreadMatch?>();
    fixture.Comments.ThreadRevealed += (sender, match) => revealed.Add(match);

    // When
    fixture.Comments.Reveal("t-1");

    // Then
    Assert.Equal(new[] { "t-1" }, fixture.Comments.OpenThreadIds);
    Assert.Equal(new[] { fixture.Boxes[0].Key }, Assert.Single(revealed)!.BoxKeys);
  }

  [Fact]
  public async Task Reveal_ThenAReadThatIsDropped_StillRevealsOnTheNewerRead()
  {
    // Given
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    Fixture fixture = new Fixture(new[] { ComponentBox(OrdersId) }, Array.Empty<MapLineViewModel>(), runner);
    fixture.Hold(ThreadOn("t-1", NoteTargetRef.ForItem(Orders)));
    Task olderRead = fixture.Comments.Reload();
    fixture.Comments.Reveal("t-1");
    Task newerRead = fixture.Comments.Reload();

    // When
    runner.FinishWorkAt(1);
    await newerRead;
    runner.FinishWorkAt(0);
    await olderRead;

    // Then
    Assert.Equal(new[] { "t-1" }, fixture.Comments.OpenThreadIds);
  }

  [Fact]
  public async Task Reveal_AnInsideThread_RaisesThreadRevealedWithNoMatch()
  {
    // Given
    Fixture fixture = new Fixture(Array.Empty<MapBoxViewModel>(), Array.Empty<MapLineViewModel>());
    ThreadPlaceDto insideShop = ThreadPlaceDto.InsideOf(PlanItemRef.ForSystem(ItemId.Parse("shop")));
    fixture.Hold(new ThreadDto("t-1", insideShop, Note("n-1"), Array.Empty<NoteDto>()));
    await fixture.Comments.Reload();
    List<ThreadMatch?> revealed = new List<ThreadMatch?>();
    fixture.Comments.ThreadRevealed += (sender, match) => revealed.Add(match);

    // When
    fixture.Comments.Reveal("t-1");

    // Then
    Assert.Equal(new[] { "t-1" }, fixture.Comments.OpenThreadIds);
    Assert.Null(Assert.Single(revealed));
  }

  [Fact]
  public void ShownThreadIdsOf_AnOpenMarker_IsAllItsThreads()
  {
    // Given
    Fixture fixture = new Fixture(Array.Empty<MapBoxViewModel>(), Array.Empty<MapLineViewModel>());
    fixture.Comments.Toggle("orders", new[] { "t-1", "t-2" });

    // When
    IReadOnlyList<string> shown = fixture.Comments.ShownThreadIdsOf("orders", new[] { "t-1", "t-2" });

    // Then
    Assert.Equal(new[] { "t-1", "t-2" }, shown);
  }

  [Fact]
  public async Task ShownThreadIdsOf_AMarkerWithAThreadOpenAlone_IsOnlyThatThread()
  {
    // Given
    Fixture fixture = new Fixture(new[] { ComponentBox(OrdersId) }, Array.Empty<MapLineViewModel>());
    fixture.Hold(ThreadOn("t-1", NoteTargetRef.ForItem(Orders)), ThreadOn("t-2", NoteTargetRef.ForItem(Orders)));
    await fixture.Comments.Reload();
    fixture.Comments.OpenAlone("t-2");

    // When
    IReadOnlyList<string> shown = fixture.Comments.ShownThreadIdsOf("orders", new[] { "t-1", "t-2" });

    // Then
    Assert.Equal(new[] { "t-2" }, shown);
  }

  [Fact]
  public void ShownThreadIdsOf_AClosedMarker_IsEmpty()
  {
    // Given
    Fixture fixture = new Fixture(Array.Empty<MapBoxViewModel>(), Array.Empty<MapLineViewModel>());

    // When
    IReadOnlyList<string> shown = fixture.Comments.ShownThreadIdsOf("orders", new[] { "t-1" });

    // Then
    Assert.Empty(shown);
  }

  internal static ThreadDto ThreadOn(string id, params NoteTargetRef[] targets)
  {
    return new ThreadDto(id, ThreadPlaceDto.OnItems(targets), Note("n-" + id), Array.Empty<NoteDto>());
  }

  internal static NoteDto Note(string id) => new NoteDto(id, "Why?", FakeOpenSystem.NoteAuthor, DateTimeOffset.UnixEpoch, null, true);

  private static MapBoxViewModel ComponentBox(ItemId id)
  {
    CodeBoxRef box = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(id));
    return MapBoxViewModel.ForCode(new CodeBoxDto(box, id.Value, "«component»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false));
  }

  private static FlowNodeDto FlowNode(string path, CodeBoxRef box)
  {
    return new FlowNodeDto(path, "member:" + box.Key!.Value, FlowNodeKind.MemberUse, "Save()", null, box, null, Array.Empty<FlowBranchDto>(), null, false, false, null, null, null)
      with { Step = new FlowStepRef(Place, path) };
  }

  // Drawn boxes and lines over a fake system with a plan open; boxes are named as the System level
  // names them, and flow nodes as a flow does.
  private sealed class Fixture
  {
    public Fixture(IReadOnlyList<MapBoxViewModel> boxes, IReadOnlyList<MapLineViewModel> lines)
      : this(boxes, lines, new InlineBackgroundRunner())
    {
    }

    public Fixture(IReadOnlyList<MapBoxViewModel> boxes, IReadOnlyList<MapLineViewModel> lines, IBackgroundRunner runner)
    {
      Boxes = boxes;
      OpenSystem = FakeOpenSystem.NewSystem();
      OpenSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(PlanId), null));
      OpenSystem.OpenPlan(FakePlans.InPlansFolder(PlanId));
      MapActivity activity = new MapActivity(runner);
      Comments = new CommentThreadsViewModel(
        OpenSystem,
        new ScriptedDialogService(),
        activity,
        () => new ThreadViewRef(PlanItemRef.ForSystem(ItemId.Parse("shop"))),
        () => boxes,
        () => lines,
        box => PlanItemRefs.NoteTargetOf(box, box.Node is CodeBoxRef node && node.Key is null ? PlanItemRef.ForComponent(node.Owner.ComponentId!) : null),
        line => NoteTargetRef.ForLine(PlanItemRefs.NoteLineOf(line, ComponentOf(line.SourceKey), ComponentOf(line.TargetKey), OpenSystem.IntegrationPatterns)));
    }

    public FakeOpenSystem OpenSystem { get; }

    public IReadOnlyList<MapBoxViewModel> Boxes { get; }

    public CommentThreadsViewModel Comments { get; }

    public void Hold(params ThreadDto[] threads) => OpenSystem.RaiseNotesChanged(threads);

    private static PlanItemRef ComponentOf(string boxKey) => PlanItemRef.ForComponent(ItemId.Parse(boxKey["component:".Length..]));
  }
}
