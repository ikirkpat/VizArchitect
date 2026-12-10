using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Feedback;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Planning.Feedback;

public class ThreadsOnViewTests
{
  private static readonly PlanItemRef Orders = PlanItemRef.ForComponent(ItemId.Parse("orders"));
  private static readonly PlanItemRef Api = PlanItemRef.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"));

  [Fact]
  public void For_OnNodeThreadWithATargetOnTheView_IsIncluded()
  {
    // Given
    NoteThread onApi = ThreadResolverTests.ThreadOn(NoteTarget.ForItem(Api), NoteTarget.ForItem(Orders));

    // When
    IReadOnlyList<NoteThread> shown = ThreadsOnView.For(new[] { onApi }, Orders);

    // Then
    Assert.Single(shown);
  }

  [Fact]
  public void For_OnNodeThreadOnlyOnTheScopeItself_IsLeftOut()
  {
    // Given
    NoteThread onOrders = ThreadResolverTests.ThreadOn(NoteTarget.ForItem(Orders));

    // When
    IReadOnlyList<NoteThread> shown = ThreadsOnView.For(new[] { onOrders }, Orders);

    // Then
    Assert.Empty(shown);
  }

  [Fact]
  public void For_InsideThreadOfTheScope_IsIncluded()
  {
    // Given
    NoteThread insideOrders = ThreadResolverTests.ThreadAt(ThreadPlace.InsideOf(Orders));

    // When
    IReadOnlyList<NoteThread> shown = ThreadsOnView.For(new[] { insideOrders }, Orders);

    // Then
    Assert.Single(shown);
  }

  [Fact]
  public void For_InsideThreadOfAnotherScope_IsLeftOut()
  {
    // Given
    NoteThread insideApi = ThreadResolverTests.ThreadAt(ThreadPlace.InsideOf(Api));
    NoteThread insideWorld = ThreadResolverTests.ThreadAt(ThreadPlace.InsideWorld());

    // When
    IReadOnlyList<NoteThread> shown = ThreadsOnView.For(new[] { insideApi, insideWorld }, Orders);

    // Then
    Assert.Empty(shown);
  }

  [Fact]
  public void For_WorldView_IncludesInsideWorldThreads()
  {
    // Given
    NoteThread insideWorld = ThreadResolverTests.ThreadAt(ThreadPlace.InsideWorld());
    NoteThread insideOrders = ThreadResolverTests.ThreadAt(ThreadPlace.InsideOf(Orders));
    NoteThread onOrders = ThreadResolverTests.ThreadOn(NoteTarget.ForItem(Orders));

    // When
    IReadOnlyList<NoteThread> shown = ThreadsOnView.For(new[] { insideWorld, insideOrders, onOrders }, null);

    // Then
    Assert.Equal(new[] { insideWorld, onOrders }, shown);
  }
}
