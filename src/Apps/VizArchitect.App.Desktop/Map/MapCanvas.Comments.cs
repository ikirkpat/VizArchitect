using System.ComponentModel;
using System.Globalization;
using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// The comments part of the map: a circle with a comment mark and a count on each item with
/// threads, and one pinned to the top-right corner for the level's inside threads. Markers are drawn
/// at a fixed size, whatever the zoom. Clicking one opens or closes its threads; a marker is drawn
/// open while any of its threads is shown, whole or opened alone from the comments list, and those
/// threads highlight their other drawn boxes. Shown only while a plan is open.
/// </summary>
public sealed partial class MapCanvas
{
  /// <summary>A comment marker's radius, in screen units.</summary>
  public const double CommentMarkerRadius = 10;

  private const double CommentCornerInset = 8;
  private const double CommentCountFontSize = 10;
  private const double CommentMarkerStroke = 1.5;

  private static readonly IBrush CommentMarkerFill = new SolidColorBrush(Color.FromRgb(0xFF, 0xE0, 0x8A));
  private static readonly IBrush OpenCommentMarkerFill = new SolidColorBrush(Color.FromRgb(0xF5, 0xB9, 0x2E));
  private static readonly IPen CommentMarkerPen = new Pen(new SolidColorBrush(Color.FromRgb(0x8A, 0x6D, 0x10)), CommentMarkerStroke);

  private CommentThreadsViewModel? watchedComments;
  private IReadOnlyList<Point> lastMarkerSpots = Array.Empty<Point>();
  private bool isCommentsMovedPosted;

  /// <summary>
  /// Raised after the markers were drawn somewhere else, or opened or closed, so the open threads
  /// can follow them.
  /// </summary>
  public event EventHandler? CommentsMoved;

  /// <summary>
  /// The comment markers on the level shown, where it's drawn now; none with no plan open.
  /// </summary>
  public IReadOnlyList<CommentMarker> CommentMarkers
  {
    get
    {
      CommentThreadsViewModel? comments = Level?.Comments;
      if (comments is null)
      {
        return Array.Empty<CommentMarker>();
      }

      List<string> insideIds = comments.Inside.Select(thread => thread.Id).ToList();
      return CommentMarkerLayout.Place(comments.Threads, insideIds, LaidOutBoxes, DrawnLines, ShownMapArea());
    }
  }

  /// <summary>
  /// Where a marker's center is drawn, in screen units: the corner marker sits just inside the
  /// top-right corner.
  /// </summary>
  public Point ScreenSpotOf(CommentMarker marker)
  {
    if (marker.IsInside)
    {
      double inset = CommentCornerInset + CommentMarkerRadius;
      return new Point(Bounds.Width - inset, inset);
    }

    return Viewport.ToScreenPoint(marker.Spot);
  }

  // Whether a box is another drawn item of an open marker's threads.
  private bool IsCommentHighlighted(string boxKey)
  {
    CommentThreadsViewModel? comments = Level?.Comments;
    if (comments is null || (comments.OpenAnchors.Count == 0 && comments.OpenThreadIds.Count == 0))
    {
      return false;
    }

    HashSet<string> shownThreadIds = CommentMarkers
      .SelectMany(marker => comments.ShownThreadIdsOf(marker.AnchorKey, marker.ThreadIds))
      .ToHashSet();
    return comments.Threads.Any(match => shownThreadIds.Contains(match.Thread.Id) && match.BoxKeys.Contains(boxKey) && !comments.OpenAnchors.Contains(boxKey));
  }

  private void WatchComments(MapLevelViewModel? level)
  {
    if (watchedComments is not null)
    {
      watchedComments.PropertyChanged -= OnCommentsChanged;
    }

    watchedComments = level?.Comments;
    if (watchedComments is not null)
    {
      watchedComments.PropertyChanged += OnCommentsChanged;
    }

    InvalidateVisual();
    PostCommentsMoved();
  }

  private void OnCommentsChanged(object? sender, PropertyChangedEventArgs args)
  {
    InvalidateVisual();
    PostCommentsMoved();
  }

  // A left click on a marker opens all its threads, or closes it when any are shown.
  private bool HandleCommentPress(PointerPressedEventArgs args)
  {
    if (!args.GetCurrentPoint(this).Properties.IsLeftButtonPressed || Level is null)
    {
      return false;
    }

    Point pressedAt = args.GetPosition(this);
    CommentMarker? pressed = CommentMarkers.LastOrDefault(marker => IsOnMarker(pressedAt, marker));
    if (pressed is null)
    {
      return false;
    }

    Level.Comments.Toggle(pressed.AnchorKey, pressed.ThreadIds);
    args.Handled = true;
    return true;
  }

  private bool IsOnMarker(Point screenPoint, CommentMarker marker)
  {
    Vector fromCenter = screenPoint - ScreenSpotOf(marker);
    return fromCenter.Length <= CommentMarkerRadius;
  }

  // Drawn in screen units, over everything else, at a fixed size.
  private void DrawCommentMarkers(DrawingContext context)
  {
    CommentThreadsViewModel? comments = Level?.Comments;
    IReadOnlyList<CommentMarker> markers = CommentMarkers;
    List<Point> spots = new List<Point>();
    foreach (CommentMarker marker in markers)
    {
      Point center = ScreenSpotOf(marker);
      spots.Add(center);
      bool isOpen = comments?.ShownThreadIdsOf(marker.AnchorKey, marker.ThreadIds).Count > 0;
      IBrush fill = isOpen ? OpenCommentMarkerFill : CommentMarkerFill;
      context.DrawEllipse(fill, CommentMarkerPen, center, CommentMarkerRadius, CommentMarkerRadius);

      FormattedText count = LineText(marker.Count.ToString(CultureInfo.CurrentCulture), CommentCountFontSize, TextColor);
      Point origin = new Point(center.X - (count.Width / 2), center.Y - (count.Height / 2));
      context.DrawText(count, origin);
    }

    if (!spots.SequenceEqual(lastMarkerSpots))
    {
      lastMarkerSpots = spots;
      PostCommentsMoved();
    }
  }

  // Drawing can't change the layer's children, so the layer is told once drawing is done.
  private void PostCommentsMoved()
  {
    if (isCommentsMovedPosted)
    {
      return;
    }

    isCommentsMovedPosted = true;
    Dispatcher.UIThread.Post(() =>
    {
      isCommentsMovedPosted = false;
      CommentsMoved?.Invoke(this, EventArgs.Empty);
    });
  }

  // The part of the map shown, in map units.
  private Rect ShownMapArea()
  {
    Point topLeft = Viewport.ToMapPoint(new Point(0, 0));
    Point bottomRight = Viewport.ToMapPoint(new Point(Bounds.Width, Bounds.Height));
    return new Rect(topLeft, bottomRight);
  }
}
