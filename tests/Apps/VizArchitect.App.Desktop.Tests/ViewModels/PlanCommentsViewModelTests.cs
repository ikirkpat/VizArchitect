using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class PlanCommentsViewModelTests
{
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");

  [Fact]
  public async Task Collapse_HidesTheRowsAndKeepsTheHeading()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    openSystem.ListedThreads = new[] { Listed("t-1") };
    PlanCommentsViewModel comments = CommentsOf(openSystem);
    await comments.Reload();

    // When
    comments.IsCollapsed = true;

    // Then
    Assert.False(comments.AreRowsShown);
    Assert.Equal("Comments (1)", comments.HeadingText);
  }

  [Theory]
  [InlineData(false, "Collapse")]
  [InlineData(true, "Expand")]
  public void CollapseButtonText_SaysWhatClickingItDoes(bool isCollapsed, string expected)
  {
    // Given
    PlanCommentsViewModel comments = CommentsOf(SystemWithPlanOpen());

    // When
    comments.IsCollapsed = isCollapsed;

    // Then
    Assert.Equal(expected, comments.CollapseButtonText);
  }

  [Fact]
  public async Task Reload_WithAPlanOpen_ListsARowPerThreadOldestFirst()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    openSystem.ListedThreads = new[] { Listed("t-1"), Listed("t-2") };
    PlanCommentsViewModel comments = new PlanCommentsViewModel(openSystem, InlineActivity(), (thread, way) => { }, () => CodeGrouping.Namespace);

    // When
    await comments.Reload();

    // Then
    Assert.Equal(new[] { "t-1", "t-2" }, comments.Rows.Select(row => row.Listed.Thread.Id));
    Assert.Equal("Comments (2)", comments.HeadingText);
    Assert.False(comments.IsEmpty);
  }

  [Fact]
  public async Task Reload_WithNoPlanOpen_IsEmptyAndDoesNotRead()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    PlanCommentsViewModel comments = new PlanCommentsViewModel(openSystem, InlineActivity(), (thread, way) => { }, () => CodeGrouping.Namespace);

    // When
    await comments.Reload();

    // Then
    Assert.Empty(comments.Rows);
    Assert.Equal(0, openSystem.ThreadListReads);
  }

  [Fact]
  public async Task Reload_NoThreads_IsEmptyAndCountsNone()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    PlanCommentsViewModel comments = new PlanCommentsViewModel(openSystem, InlineActivity(), (thread, way) => { }, () => CodeGrouping.Namespace);

    // When
    await comments.Reload();

    // Then
    Assert.True(comments.IsEmpty);
    Assert.Equal("Comments (0)", comments.HeadingText);
  }

  [Fact]
  public async Task Reload_ANewerReadStartedMeanwhile_DropsTheOlderRead()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    PlanCommentsViewModel comments = new PlanCommentsViewModel(openSystem, new MapActivity(runner), (thread, way) => { }, () => CodeGrouping.Namespace);
    Task olderRead = comments.Reload();
    Task newerRead = comments.Reload();

    // When
    openSystem.ListedThreads = new[] { Listed("t-new") };
    runner.FinishWorkAt(1);
    await newerRead;
    openSystem.ListedThreads = new[] { Listed("t-old") };
    runner.FinishWorkAt(0);
    await olderRead;

    // Then
    Assert.Equal(new[] { "t-new" }, comments.Rows.Select(row => row.Listed.Thread.Id));
  }

  [Fact]
  public async Task Rows_ShowCallsShowWithTheRowsThread()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    ListedThreadDto listed = Listed("t-1");
    openSystem.ListedThreads = new[] { listed };
    List<ListedThreadDto> shown = new List<ListedThreadDto>();
    PlanCommentsViewModel comments = new PlanCommentsViewModel(openSystem, InlineActivity(), (thread, way) => shown.Add(thread), () => CodeGrouping.Namespace);
    await comments.Reload();

    // When
    comments.Rows[0].ShowCommand.Execute(null);

    // Then
    Assert.Equal(new[] { listed }, shown);
  }

  [Fact]
  public async Task ShowThread_InNewTab_OpensThreadThere()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    ListedThreadDto listed = Listed("t-1");
    openSystem.ListedThreads = new[] { listed };
    List<(ListedThreadDto Thread, OpenWay Way)> shown = new List<(ListedThreadDto Thread, OpenWay Way)>();
    PlanCommentsViewModel comments = new PlanCommentsViewModel(openSystem, InlineActivity(), (thread, way) => shown.Add((thread, way)), () => CodeGrouping.Namespace);
    await comments.Reload();

    // When
    comments.Rows[0].ShowInCommand.Execute(OpenWay.NewTabBehind);

    // Then
    Assert.Equal((listed, OpenWay.NewTabBehind), Assert.Single(shown));
  }

  internal static ListedThreadDto Listed(string threadId)
  {
    PlanItemRef orders = PlanItemRef.ForComponent(ItemId.Parse("orders"));
    NoteTargetRef target = NoteTargetRef.ForItem(orders);
    NoteDto comment = new NoteDto("n-" + threadId, "Why?", FakeOpenSystem.NoteAuthor, DateTimeOffset.UnixEpoch, null, true);
    ThreadDto thread = new ThreadDto(threadId, ThreadPlaceDto.OnItems(new[] { target }), comment, Array.Empty<NoteDto>());
    NamedTargetDto named = new NamedTargetDto(target, "Orders", null);
    ThreadViewRef showsIn = new ThreadViewRef(PlanItemRef.ForSystem(ItemId.Parse("shop")));
    return new ListedThreadDto(thread, new[] { named }, null, showsIn);
  }

  internal static PlanCommentsViewModel CommentsOf(IOpenSystem openSystem) => new PlanCommentsViewModel(openSystem, InlineActivity(), (thread, way) => { }, () => CodeGrouping.Namespace);

  private static MapActivity InlineActivity() => new MapActivity(new InlineBackgroundRunner());

  private static FakeOpenSystem SystemWithPlanOpen()
  {
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    PlanDto plan = new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(PlanId), null);
    openSystem.StartWithPlans(plan);
    openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId));
    return openSystem;
  }
}
