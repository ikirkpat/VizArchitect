using VizArchitect.Core.Api;
using VizArchitect.Core.ApiAdapters;
using VizArchitect.Core.Planning.Feedback;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.CodeMaps;
using VizArchitect.Core.Tests.Planning.Feedback;
using VizArchitect.Domain.Common;
using CorePlanItemRef = VizArchitect.Core.Planning.PlanItemRef;

namespace VizArchitect.Core.Tests.ApiAdapters;

public class ThreadMapperTests
{
  private static readonly NoteAuthor IanAsAgent = new NoteAuthor("ian@example.com", true);
  private static readonly CodeOwner Api = CodeOwner.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"));
  private static readonly CorePlanItemRef ApiBuildUnit = CorePlanItemRef.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"));
  private static readonly CorePlanItemRef OrdersNamespace = CorePlanItemRef.ForCode(ItemKind.Namespace, Api, CodeKey.Parse("N:Shop.Orders"));
  private static readonly CorePlanItemRef Order = CorePlanItemRef.ForCode(ItemKind.Type, Api, CodeKey.Parse("T:Shop.Orders.Order"));
  private static readonly CorePlanItemRef Root = CorePlanItemRef.ForCode(ItemKind.Type, Api, CodeKey.Parse("T:Shop.Root"));

  [Fact]
  public void ThreadOf_SetsIsMineWhenNameAndAgentFlagMatchTheAppsAuthor()
  {
    // Given
    NoteThread thread = ThreadWithReplyBy(IanAsAgent);

    // When
    ThreadDto dto = ThreadMapper.ThreadOf(thread, IanAsAgent);

    // Then
    Assert.False(dto.Comment.IsMine);
    Assert.True(Assert.Single(dto.Replies).IsMine);
  }

  [Fact]
  public void ThreadOf_IsMineFalseForSameEmailOtherKind()
  {
    // Given
    NoteThread thread = ThreadWithReplyBy(IanAsAgent);

    // When
    ThreadDto dto = ThreadMapper.ThreadOf(thread, PlanThreadsTests.Ian);

    // Then
    Assert.True(dto.Comment.IsMine);
    Assert.False(Assert.Single(dto.Replies).IsMine);
  }

  [Fact]
  public void ListedOf_ANodeTarget_NamesItAsTheShownSystemDoesAndShowsInItsParent()
  {
    // Given
    SoftwareSystem shown = CodeMapBuilderTests.SystemWithApiCode();
    NoteThread thread = ThreadResolverTests.ThreadOn(NoteTarget.ForItem(Order));

    // When
    ListedThreadDto listed = ThreadMapper.ListedOf(thread, PlanThreadsTests.Ian, shown, CodeGrouping.Namespace);

    // Then
    NamedTargetDto target = Assert.Single(listed.Targets);
    Assert.Equal("Order", target.Name);
    Assert.Null(target.ToName);
    Assert.Equal(new ThreadViewRef(PlanMapper.ToRef(OrdersNamespace)), listed.ShowsIn);
  }

  [Fact]
  public void ListedOf_ALineTarget_NamesBothEnds()
  {
    // Given
    SoftwareSystem shown = CodeMapBuilderTests.SystemWithApiCode();
    NoteThread thread = ThreadResolverTests.ThreadOn(NoteTarget.ForLine(new NoteLine(Order, Root, null)));

    // When
    ListedThreadDto listed = ThreadMapper.ListedOf(thread, PlanThreadsTests.Ian, shown, CodeGrouping.Namespace);

    // Then
    NamedTargetDto target = Assert.Single(listed.Targets);
    Assert.Equal("Order", target.Name);
    Assert.Equal("Root", target.ToName);
  }

  [Fact]
  public void ListedOf_AnInsideComment_NamesItsScope()
  {
    // Given
    SoftwareSystem shown = CodeMapBuilderTests.SystemWithApiCode();
    NoteThread thread = ThreadResolverTests.ThreadAt(ThreadPlace.InsideOf(ApiBuildUnit));

    // When
    ListedThreadDto listed = ThreadMapper.ListedOf(thread, PlanThreadsTests.Ian, shown, CodeGrouping.Namespace);

    // Then
    Assert.Equal("Orders API", listed.InsideName);
    Assert.Empty(listed.Targets);
    Assert.Equal(new ThreadViewRef(PlanMapper.ToRef(ApiBuildUnit)), listed.ShowsIn);
  }

  [Fact]
  public void ListedOf_AWorldViewComment_HasNoInsideNameAndShowsInTheWorld()
  {
    // Given
    SoftwareSystem shown = CodeMapBuilderTests.SystemWithApiCode();
    NoteThread thread = ThreadResolverTests.ThreadAt(ThreadPlace.InsideWorld());

    // When
    ListedThreadDto listed = ThreadMapper.ListedOf(thread, PlanThreadsTests.Ian, shown, CodeGrouping.Namespace);

    // Then
    Assert.Null(listed.InsideName);
    Assert.Equal(new ThreadViewRef(null), listed.ShowsIn);
  }

  // Ian (a person) comments on Orders; the reply is by the given author.
  private static NoteThread ThreadWithReplyBy(NoteAuthor author)
  {
    Note comment = new Note("n-00000001", "Why?", PlanThreadsTests.Ian, PlanThreadsTests.Ten, null);
    Note reply = new Note("n-00000002", "Because.", author, PlanThreadsTests.Ten, null);
    return new NoteThread("t-00000001", PlanThreadsTests.OnOrders, comment, new[] { reply });
  }
}
