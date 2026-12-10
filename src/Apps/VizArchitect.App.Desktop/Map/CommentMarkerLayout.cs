using System.Globalization;
using Avalonia;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Places a level's comment markers: one per thread on its top-left drawn item (a box's top-right
/// corner, or a line's label spot), threads on the same item sharing one marker with a count, and
/// one marker for every inside thread in the top-right corner of the area shown.
/// </summary>
public static class CommentMarkerLayout
{
  /// <summary>The anchor key of the marker holding the inside threads.</summary>
  public const string InsideAnchorKey = "comments:inside";

  private const string LineAnchorFormat = "line:{0}->{1}:{2}";

  /// <summary>
  /// The markers for a level's threads, in the order their first thread came.
  /// </summary>
  /// <param name="matches">The threads on nodes and lines, with what they're drawn as.</param>
  /// <param name="insideThreadIds">The inside threads of the level's scope, oldest first.</param>
  /// <param name="boxSpots">Where each drawn box is, by key, in map units.</param>
  /// <param name="lines">The lines drawn, and where.</param>
  /// <param name="shownArea">The part of the map shown, in map units.</param>
  public static IReadOnlyList<CommentMarker> Place(
    IReadOnlyList<ThreadMatch> matches,
    IReadOnlyList<string> insideThreadIds,
    IReadOnlyDictionary<string, Rect> boxSpots,
    IReadOnlyList<DrawnLine> lines,
    Rect shownArea)
  {
    Dictionary<MapLineViewModel, Point> lineSpots = new Dictionary<MapLineViewModel, Point>();
    foreach (DrawnLine drawn in lines)
    {
      lineSpots.TryAdd(drawn.Line, drawn.LabelSpot);
    }

    List<string> anchorOrder = new List<string>();
    Dictionary<string, Point> spots = new Dictionary<string, Point>();
    Dictionary<string, List<string>> threadIds = new Dictionary<string, List<string>>();
    foreach (ThreadMatch match in matches)
    {
      if (AnchorOf(match, boxSpots, lineSpots) is not (string key, Point spot))
      {
        continue;
      }

      if (!threadIds.TryGetValue(key, out List<string>? ids))
      {
        ids = new List<string>();
        threadIds[key] = ids;
        spots[key] = spot;
        anchorOrder.Add(key);
      }

      ids.Add(match.Thread.Id);
    }

    List<CommentMarker> markers = anchorOrder.Select(key => new CommentMarker(key, spots[key], threadIds[key])).ToList();
    if (insideThreadIds.Count > 0)
    {
      markers.Add(new CommentMarker(InsideAnchorKey, shownArea.TopRight, insideThreadIds, IsInside: true));
    }

    return markers;
  }

  /// <summary>
  /// The anchor key of a line's marker: its two boxes and its label.
  /// </summary>
  public static string AnchorKeyOf(MapLineViewModel line)
  {
    return string.Format(CultureInfo.InvariantCulture, LineAnchorFormat, line.SourceKey, line.TargetKey, line.Label);
  }

  // The thread's top-left drawn item, top first then left, with where its marker goes.
  private static (string Key, Point Spot)? AnchorOf(ThreadMatch match, IReadOnlyDictionary<string, Rect> boxSpots, Dictionary<MapLineViewModel, Point> lineSpots)
  {
    IEnumerable<(string Key, Point Spot)> boxes = match.BoxKeys
      .Where(boxSpots.ContainsKey)
      .Select(key => (key, boxSpots[key].TopRight));
    IEnumerable<(string Key, Point Spot)> drawnLines = match.Lines
      .Where(lineSpots.ContainsKey)
      .Select(line => (AnchorKeyOf(line), lineSpots[line]));
    List<(string Key, Point Spot, Point Corner)> candidates = boxes
      .Select(box => (box.Key, box.Spot, boxSpots[box.Key].TopLeft))
      .Concat(drawnLines.Select(line => (line.Key, line.Spot, line.Spot)))
      .ToList();
    if (candidates.Count == 0)
    {
      return null;
    }

    (string Key, Point Spot, Point Corner) first = candidates.OrderBy(candidate => candidate.Corner.Y).ThenBy(candidate => candidate.Corner.X).First();
    return (first.Key, first.Spot);
  }
}
