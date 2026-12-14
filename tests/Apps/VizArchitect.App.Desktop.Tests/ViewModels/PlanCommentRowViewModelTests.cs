using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class PlanCommentRowViewModelTests
{
  private static readonly NoteAuthorDto Dana = new NoteAuthorDto("dana@example.com", false);
  private static readonly NoteAuthorDto Agent = new NoteAuthorDto("agent@example.com", true);
  private static readonly PlanItemRef Billing = PlanItemRef.ForComponent(ItemId.Parse("billing"));
  private static readonly PlanItemRef Orders = PlanItemRef.ForComponent(ItemId.Parse("orders"));

  [Fact]
  public void Where_ThreeOrFewerTargets_ListsEveryName()
  {
    // Given
    ListedThreadDto listed = ListedOn(Node("Invoice"), Node("Orders"));

    // When
    PlanCommentRowViewModel row = new PlanCommentRowViewModel(listed, (thread, way) => { });

    // Then
    Assert.Equal("Invoice, Orders", row.Where);
  }

  [Fact]
  public void Where_MoreThanThreeTargets_ListsThreeAndCountsTheRest()
  {
    // Given
    ListedThreadDto listed = ListedOn(Node("A"), Node("B"), Node("C"), Node("D"), Node("E"));

    // When
    PlanCommentRowViewModel row = new PlanCommentRowViewModel(listed, (thread, way) => { });

    // Then
    Assert.Equal("A, B, C +2 more", row.Where);
  }

  [Fact]
  public void Where_ALine_NamesBothEnds()
  {
    // Given
    NoteTargetRef line = NoteTargetRef.ForLine(new NoteLineRef(Orders, Billing, null));
    ListedThreadDto listed = ListedOn(new NamedTargetDto(line, "Orders", "Billing"));

    // When
    PlanCommentRowViewModel row = new PlanCommentRowViewModel(listed, (thread, way) => { });

    // Then
    Assert.Equal("Orders → Billing", row.Where);
  }

  [Fact]
  public void Where_AnInsideComment_SaysInsideItsScope()
  {
    // Given
    ThreadDto thread = ThreadAt(ThreadPlaceDto.InsideOf(Billing), Dana);
    ListedThreadDto listed = new ListedThreadDto(thread, Array.Empty<NamedTargetDto>(), "Billing", new ThreadViewRef(Billing));

    // When
    PlanCommentRowViewModel row = new PlanCommentRowViewModel(listed, (thread, way) => { });

    // Then
    Assert.Equal("Inside Billing", row.Where);
  }

  [Fact]
  public void Where_AWorldViewComment_SaysWorldView()
  {
    // Given
    ThreadDto thread = ThreadAt(ThreadPlaceDto.InsideWorld(), Dana);
    ListedThreadDto listed = new ListedThreadDto(thread, Array.Empty<NamedTargetDto>(), null, new ThreadViewRef(null));

    // When
    PlanCommentRowViewModel row = new PlanCommentRowViewModel(listed, (thread, way) => { });

    // Then
    Assert.Equal("World view", row.Where);
  }

  [Fact]
  public void AuthorText_IsTheCommentsAuthorAndWhetherAnAgentWroteIt()
  {
    // Given
    ListedThreadDto byAgent = ListedOn(Agent, Node("Invoice"));

    // When
    PlanCommentRowViewModel row = new PlanCommentRowViewModel(byAgent, (thread, way) => { });

    // Then
    Assert.Equal("agent (agent@example.com)", row.AuthorText);
  }

  [Theory]
  [InlineData(0, "0 replies")]
  [InlineData(1, "1 reply")]
  [InlineData(2, "2 replies")]
  public void ReplyCountText_CountsRepliesOnly(int replyCount, string expected)
  {
    // Given
    ListedThreadDto listed = WithReplies(ListedOn(Node("Invoice")), Enumerable.Repeat(Dana, replyCount).ToArray());

    // When
    PlanCommentRowViewModel row = new PlanCommentRowViewModel(listed, (thread, way) => { });

    // Then
    Assert.Equal(expected, row.ReplyCountText);
  }

  [Fact]
  public void LastReplierText_NoReplies_IsNone()
  {
    // Given
    ListedThreadDto listed = ListedOn(Node("Invoice"));

    // When
    PlanCommentRowViewModel row = new PlanCommentRowViewModel(listed, (thread, way) => { });

    // Then
    Assert.Null(row.LastReplierText);
    Assert.False(row.HasLastReplier);
  }

  [Fact]
  public void LastReplierText_WithReplies_IsTheLastRepliesAuthorAndKind()
  {
    // Given
    ListedThreadDto listed = WithReplies(ListedOn(Node("Invoice")), Dana, Agent);

    // When
    PlanCommentRowViewModel row = new PlanCommentRowViewModel(listed, (thread, way) => { });

    // Then
    Assert.Equal("last: agent (agent@example.com)", row.LastReplierText);
    Assert.True(row.HasLastReplier);
  }

  [Fact]
  public void ShowCommand_CallsShowWithItsThread()
  {
    // Given
    ListedThreadDto listed = ListedOn(Node("Invoice"));
    List<ListedThreadDto> shown = new List<ListedThreadDto>();
    PlanCommentRowViewModel row = new PlanCommentRowViewModel(listed, (thread, way) => shown.Add(thread));

    // When
    row.ShowCommand.Execute(null);

    // Then
    Assert.Equal(new[] { listed }, shown);
  }

  private static NamedTargetDto Node(string name)
  {
    PlanItemRef item = PlanItemRef.ForComponent(ItemId.Parse(name.ToLowerInvariant()));
    return new NamedTargetDto(NoteTargetRef.ForItem(item), name, null);
  }

  private static ListedThreadDto ListedOn(params NamedTargetDto[] targets) => ListedOn(Dana, targets);

  private static ListedThreadDto ListedOn(NoteAuthorDto author, params NamedTargetDto[] targets)
  {
    ThreadPlaceDto place = ThreadPlaceDto.OnItems(targets.Select(target => target.Target).ToList());
    ThreadDto thread = ThreadAt(place, author);
    return new ListedThreadDto(thread, targets, null, new ThreadViewRef(null));
  }

  private static ListedThreadDto WithReplies(ListedThreadDto listed, params NoteAuthorDto[] authors)
  {
    List<NoteDto> replies = authors.Select((author, index) => NoteBy(author, "n-" + (index + 2))).ToList();
    return listed with { Thread = listed.Thread with { Replies = replies } };
  }

  private static ThreadDto ThreadAt(ThreadPlaceDto place, NoteAuthorDto author)
  {
    return new ThreadDto("t-1", place, NoteBy(author, "n-1"), Array.Empty<NoteDto>());
  }

  private static NoteDto NoteBy(NoteAuthorDto author, string id)
  {
    return new NoteDto(id, "Why?", author, DateTimeOffset.UnixEpoch, null, false);
  }
}
