using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Feedback;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Planning.Feedback;

public class ThreadFiltersTests
{
  private static readonly NoteTarget Orders = NoteTarget.ForItem(PlanItemRef.ForComponent(ItemId.Parse("orders")));
  private static readonly NoteTarget Billing = NoteTarget.ForItem(PlanItemRef.ForComponent(ItemId.Parse("billing")));

  [Fact]
  public void Match_NoFilter_AllOldestFirst()
  {
    // Given
    NoteThread later = ThreadAt("t-2", 2, Orders);
    NoteThread earlier = ThreadAt("t-1", 1, Billing);

    // When
    IReadOnlyList<NoteThread> matched = ThreadFilters.Match(new[] { later, earlier }, null, false);

    // Then
    Assert.Equal(new[] { "t-1", "t-2" }, matched.Select(thread => thread.Id));
  }

  [Fact]
  public void Match_On_OnlyThreadsWithThatTargetFound()
  {
    // Given
    NoteThread onOrders = ThreadAt("t-1", 1, Orders, Billing);
    NoteThread onBilling = ThreadAt("t-2", 2, Billing);

    // When
    IReadOnlyList<NoteThread> matched = ThreadFilters.Match(new[] { onOrders, onBilling }, Orders, false);

    // Then
    Assert.Equal(new[] { "t-1" }, matched.Select(thread => thread.Id));
  }

  [Fact]
  public void Match_Waiting_OnlyThreadsWhoseLastNoteIsNotAnAgents()
  {
    // Given
    NoteThread answered = ThreadAt("t-1", 1, Orders) with { Replies = new[] { NoteBy(PlanThreadsTests.Agent) } };
    NoteThread asked = ThreadAt("t-2", 2, Orders);
    NoteThread askedAgain = ThreadAt("t-3", 3, Orders) with { Replies = new[] { NoteBy(PlanThreadsTests.Agent), NoteBy(PlanThreadsTests.Ian) } };

    // When
    IReadOnlyList<NoteThread> matched = ThreadFilters.Match(new[] { answered, asked, askedAgain }, null, true);

    // Then
    Assert.Equal(new[] { "t-2", "t-3" }, matched.Select(thread => thread.Id));
  }

  [Fact]
  public void Match_OnAndWaiting_Both()
  {
    // Given
    NoteThread onBilling = ThreadAt("t-1", 1, Billing);
    NoteThread answeredOnOrders = ThreadAt("t-2", 2, Orders) with { Replies = new[] { NoteBy(PlanThreadsTests.Agent) } };
    NoteThread askedOnOrders = ThreadAt("t-3", 3, Orders);

    // When
    IReadOnlyList<NoteThread> matched = ThreadFilters.Match(new[] { onBilling, answeredOnOrders, askedOnOrders }, Orders, true);

    // Then
    Assert.Equal(new[] { "t-3" }, matched.Select(thread => thread.Id));
  }

  private static NoteThread ThreadAt(string id, int hour, params NoteTarget[] targets)
  {
    Note comment = new Note("n-" + id, "Why?", PlanThreadsTests.Ian, PlanThreadsTests.Ten.AddHours(hour), null);
    return new NoteThread(id, ThreadPlace.OnItems(targets), comment, Array.Empty<Note>());
  }

  private static Note NoteBy(NoteAuthor author) => new Note("n-reply", "…", author, PlanThreadsTests.Ten, null);
}
