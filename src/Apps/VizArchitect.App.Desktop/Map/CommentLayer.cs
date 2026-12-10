using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// The layer over the map that holds the open comment threads, each open marker's threads one under
/// another just right of the marker (left of it for the corner marker). It follows the map as it's
/// panned and zoomed, and as markers open, close and move.
/// </summary>
public sealed class CommentLayer : Canvas
{
  /// <summary>Defines <see cref="Map"/>.</summary>
  public static readonly StyledProperty<MapCanvas?> MapProperty =
    AvaloniaProperty.Register<CommentLayer, MapCanvas?>(nameof(Map));

  private const double GapFromMarker = 4;
  private const double ThreadGap = 6;

  private readonly Dictionary<string, OpenMarker> shown = new Dictionary<string, OpenMarker>();

  /// <summary>The map whose open markers this layer shows the threads of.</summary>
  public MapCanvas? Map
  {
    get => GetValue(MapProperty);
    set => SetValue(MapProperty, value);
  }

  /// <inheritdoc />
  protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
  {
    base.OnPropertyChanged(change);

    if (change.Property != MapProperty)
    {
      return;
    }

    if (change.GetOldValue<MapCanvas?>() is MapCanvas oldMap)
    {
      oldMap.CommentsMoved -= OnCommentsMoved;
    }

    if (change.GetNewValue<MapCanvas?>() is MapCanvas newMap)
    {
      newMap.CommentsMoved += OnCommentsMoved;
    }

    Follow();
  }

  private void OnCommentsMoved(object? sender, EventArgs args) => Follow();

  // Shows the threads of the markers open now, whole or with a thread opened alone, beside them; a
  // marker's panel is kept while it holds the same threads, so text typed in it stays.
  private void Follow()
  {
    MapCanvas? map = Map;
    CommentThreadsViewModel? comments = map?.Level?.Comments;
    List<CommentMarker> open = map is null || comments is null
      ? new List<CommentMarker>()
      : map.CommentMarkers.Where(marker => comments.ShownThreadIdsOf(marker.AnchorKey, marker.ThreadIds).Count > 0).ToList();

    foreach (string gone in shown.Keys.Except(open.Select(marker => marker.AnchorKey)).ToList())
    {
      Children.Remove(shown[gone].Panel);
      shown.Remove(gone);
    }

    foreach (CommentMarker marker in open)
    {
      IReadOnlyList<string> shownIds = comments!.ShownThreadIdsOf(marker.AnchorKey, marker.ThreadIds);
      IReadOnlyList<CommentThreadViewModel> threads = comments.ThreadViewsOf(shownIds);
      if (!shown.TryGetValue(marker.AnchorKey, out OpenMarker? openMarker) || !openMarker.Threads.SequenceEqual(threads))
      {
        if (openMarker is not null)
        {
          Children.Remove(openMarker.Panel);
        }

        openMarker = new OpenMarker(threads, PanelFor(threads, marker.IsInside));
        shown[marker.AnchorKey] = openMarker;
        Children.Add(openMarker.Panel);
      }

      Place(openMarker.Panel, map!.ScreenSpotOf(marker), marker.IsInside);
    }
  }

  private static StackPanel PanelFor(IReadOnlyList<CommentThreadViewModel> threads, bool isInside)
  {
    StackPanel panel = new StackPanel { Spacing = ThreadGap };
    panel.HorizontalAlignment = isInside ? HorizontalAlignment.Right : HorizontalAlignment.Left;
    foreach (CommentThreadViewModel thread in threads)
    {
      panel.Children.Add(new CommentThreadView(thread));
    }

    return panel;
  }

  private static void Place(Control panel, Point markerSpot, bool isInside)
  {
    double reach = MapCanvas.CommentMarkerRadius + GapFromMarker;
    double top = markerSpot.Y - MapCanvas.CommentMarkerRadius;
    double left = markerSpot.X + reach;
    if (isInside)
    {
      top = markerSpot.Y + reach;
      panel.Measure(Size.Infinity);
      left = markerSpot.X + MapCanvas.CommentMarkerRadius - panel.DesiredSize.Width;
    }

    SetLeft(panel, left);
    SetTop(panel, top);
  }

  // A marker's open panel and the threads it was built for.
  private sealed record OpenMarker(IReadOnlyList<CommentThreadViewModel> Threads, Control Panel);
}
