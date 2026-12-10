using VizArchitect.Core.Api;
using VizArchitect.Core.ApiAdapters;
using VizArchitect.Core.Planning.Feedback;
using VizArchitect.Core.Tests.Planning.Feedback;

namespace VizArchitect.Core.Tests.ApiAdapters;

public class ThreadMapperTests
{
  private static readonly NoteAuthor IanAsAgent = new NoteAuthor("ian@example.com", true);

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

  // Ian (a person) comments on Orders; the reply is by the given author.
  private static NoteThread ThreadWithReplyBy(NoteAuthor author)
  {
    Note comment = new Note("n-00000001", "Why?", PlanThreadsTests.Ian, PlanThreadsTests.Ten, null);
    Note reply = new Note("n-00000002", "Because.", author, PlanThreadsTests.Ten, null);
    return new NoteThread("t-00000001", PlanThreadsTests.OnOrders, comment, new[] { reply });
  }
}
