using Avalonia;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.ViewModels;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.Map;

public class CommentMarkerLayoutTests
{
  private static readonly Rect OrdersSpot = new Rect(100, 50, 180, 64);
  private static readonly Rect BillingSpot = new Rect(400, 50, 180, 64);
  private static readonly Rect ShownArea = new Rect(0, 0, 1000, 800);
  private static readonly ThreadDto AThread = CommentThreadsViewModelTests.ThreadOn("t-1", NoteTargetRef.ForItem(PlanItemRef.ForComponent(ItemId.Parse("orders"))));

  [Fact]
  public void Place_OneThreadOnABox_MarkerAtTheBoxsTopRight()
  {
    // Given
    ThreadMatch onOrders = new ThreadMatch(AThread, new[] { "orders" }, Array.Empty<MapLineViewModel>());

    // When
    IReadOnlyList<CommentMarker> markers = Place(new[] { onOrders });

    // Then
    CommentMarker marker = Assert.Single(markers);
    Assert.Equal("orders", marker.AnchorKey);
    Assert.Equal(OrdersSpot.TopRight, marker.Spot);
    Assert.Equal(new[] { "t-1" }, marker.ThreadIds);
  }

  [Fact]
  public void Place_ThreadOnSeveralItems_OneMarkerOnTheTopLeftDrawnItem()
  {
    // Given
    ThreadMatch onBoth = new ThreadMatch(AThread, new[] { "billing", "orders" }, Array.Empty<MapLineViewModel>());

    // When
    IReadOnlyList<CommentMarker> markers = Place(new[] { onBoth });

    // Then
    Assert.Equal("orders", Assert.Single(markers).AnchorKey);
  }

  [Fact]
  public void Place_TwoThreadsOnOneItem_OneMarkerCountTwo()
  {
    // Given
    ThreadMatch first = new ThreadMatch(AThread, new[] { "orders" }, Array.Empty<MapLineViewModel>());
    ThreadMatch second = new ThreadMatch(AThread with { Id = "t-2" }, new[] { "orders" }, Array.Empty<MapLineViewModel>());

    // When
    IReadOnlyList<CommentMarker> markers = Place(new[] { first, second });

    // Then
    CommentMarker marker = Assert.Single(markers);
    Assert.Equal(2, marker.Count);
    Assert.Equal(new[] { "t-1", "t-2" }, marker.ThreadIds);
  }

  [Fact]
  public void Place_ThreadOnALine_MarkerAtTheLinesMiddle()
  {
    // Given
    MapLineViewModel line = new MapLineViewModel(null, "orders", "billing", "calls");
    ThreadMatch onLine = new ThreadMatch(AThread, Array.Empty<string>(), new[] { line });
    DrawnLine drawn = new DrawnLine(line, new LineEnds(new Point(280, 82), new Point(400, 82)), new Point(340, 82));

    // When
    IReadOnlyList<CommentMarker> markers = CommentMarkerLayout.Place(new[] { onLine }, Array.Empty<string>(), Spots(), new[] { drawn }, ShownArea);

    // Then
    CommentMarker marker = Assert.Single(markers);
    Assert.Equal(CommentMarkerLayout.AnchorKeyOf(line), marker.AnchorKey);
    Assert.Equal(new Point(340, 82), marker.Spot);
  }

  [Fact]
  public void Place_InsideThreads_OneMarkerInTheTopRightCornerOfTheViewport()
  {
    // Given
    string[] insideIds = { "t-8", "t-9" };

    // When
    IReadOnlyList<CommentMarker> markers = CommentMarkerLayout.Place(Array.Empty<ThreadMatch>(), insideIds, Spots(), Array.Empty<DrawnLine>(), ShownArea);

    // Then
    CommentMarker marker = Assert.Single(markers);
    Assert.Equal(CommentMarkerLayout.InsideAnchorKey, marker.AnchorKey);
    Assert.True(marker.IsInside);
    Assert.Equal(ShownArea.TopRight, marker.Spot);
    Assert.Equal(2, marker.Count);
  }

  private static IReadOnlyList<CommentMarker> Place(IReadOnlyList<ThreadMatch> matches)
  {
    return CommentMarkerLayout.Place(matches, Array.Empty<string>(), Spots(), Array.Empty<DrawnLine>(), ShownArea);
  }

  private static Dictionary<string, Rect> Spots() => new Dictionary<string, Rect> { ["orders"] = OrdersSpot, ["billing"] = BillingSpot };
}
