using VizArchitect.App.Cli.Output;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Tests.Output;

public class OutputMapperThreadTests
{
  private static readonly PlanItemRef Orders = PlanItemRef.ForComponent(ItemId.Parse("orders"));
  private static readonly PlanItemRef Billing = PlanItemRef.ForComponent(ItemId.Parse("billing"));
  private static readonly NoteAuthorDto Ian = new NoteAuthorDto("ian@example.com", false);
  private static readonly NoteAuthorDto Agent = new NoteAuthorDto("ian@example.com", true);
  private static readonly DateTimeOffset Ten = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

  [Fact]
  public void ThreadOf_PrintsTargetsAsTextAndNotesInOrder()
  {
    // Given
    NoteTargetRef line = NoteTargetRef.ForLine(new NoteLineRef(Orders, Billing, ItemId.Parse("rest-api")));
    ThreadPlaceDto place = ThreadPlaceDto.OnItems(new[] { NoteTargetRef.ForItem(Orders), line });
    NoteDto comment = new NoteDto("n-00000001", "Why?", Ian, Ten, null, false);
    NoteDto reply = new NoteDto("n-00000002", "Because.", Agent, Ten, Ten.AddHours(1), true);
    ThreadDto thread = new ThreadDto("t-00000001", place, comment, new[] { reply });
    StringWriter text = new StringWriter();

    // When
    SingleThreadOutput output = OutputMapper.ThreadOf(thread);
    new AnswerWriter(text).Ok(output, false);

    // Then
    Assert.Equal("t-00000001", output.Thread.Id);
    Assert.Equal(new[] { "component:orders", "line:rest-api:component:orders->component:billing" }, output.Thread.On);
    Assert.Null(output.Thread.Inside);
    Assert.Null(output.Thread.InsideWorld);
    Assert.Equal(new[] { "n-00000001", "n-00000002" }, output.Thread.Notes.Select(note => note.Id));
    Assert.Equal(new AuthorOutput("ian@example.com", true), output.Thread.Notes[1].Author);
    Assert.Equal(Ten.AddHours(1), output.Thread.Notes[1].EditedAt);
    string json = text.ToString();
    Assert.Single(json.Split("\"editedAt\"").Skip(1));
    Assert.DoesNotContain("\"insideWorld\"", json);
  }

  [Fact]
  public void ThreadOf_InsideWorld_SaysSo()
  {
    // Given
    NoteDto comment = new NoteDto("n-00000001", "About everything", Ian, Ten, null, false);
    ThreadDto thread = new ThreadDto("t-00000001", ThreadPlaceDto.InsideWorld(), comment, Array.Empty<NoteDto>());

    // When
    SingleThreadOutput output = OutputMapper.ThreadOf(thread);

    // Then
    Assert.True(output.Thread.InsideWorld);
    Assert.Empty(output.Thread.On);
  }

  [Fact]
  public void ThreadListOf_PrintsReplyCountAndLastReplyBy_NoText()
  {
    // Given
    NoteDto comment = new NoteDto("n-00000001", "Why?", Ian, Ten, null, false);
    NoteDto reply = new NoteDto("n-00000002", "Because.", Agent, Ten, null, true);
    ThreadPlaceDto onOrders = ThreadPlaceDto.OnItems(new[] { NoteTargetRef.ForItem(Orders) });
    ThreadDto answered = new ThreadDto("t-00000001", onOrders, comment, new[] { reply });
    ThreadDto asked = new ThreadDto("t-00000002", ThreadPlaceDto.InsideOf(Orders), comment, Array.Empty<NoteDto>());
    StringWriter text = new StringWriter();

    // When
    ThreadListOutput output = OutputMapper.ThreadListOf(new[] { answered, asked });
    new AnswerWriter(text).Ok(output, false);

    // Then
    Assert.Equal(new[] { 1, 0 }, output.Threads.Select(thread => thread.ReplyCount));
    Assert.Equal(new AuthorOutput("ian@example.com", false), output.Threads[0].Author);
    Assert.Equal(new AuthorOutput("ian@example.com", true), output.Threads[0].LastReplyBy);
    Assert.Null(output.Threads[1].LastReplyBy);
    Assert.Equal("component:orders", output.Threads[1].Inside);
    Assert.DoesNotContain("Why?", text.ToString());
  }
}
