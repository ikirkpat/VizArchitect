using Avalonia;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// One row of spots that follows a region's outer edge, a set depth inside it.
/// </summary>
public sealed class CurvedRow
{
  private const double DegreesPerSpot = 1.5;
  private const int FewestSpots = 24;

  private readonly RegionOutline outline;
  private readonly double depth;
  private readonly IReadOnlyList<Point> spots;

  // How far inside the nearest border each spot is.
  private readonly IReadOnlyList<double> room;

  public CurvedRow(RegionOutline outline, double depth)
  {
    this.outline = outline;
    this.depth = depth;
    int count = Math.Max(FewestSpots, (int)(outline.Sweep / DegreesPerSpot));
    spots = Enumerable.Range(0, count + 1)
      .Select(index => outline.SpotAtDepth(outline.Start + (index * outline.Sweep / count), depth))
      .ToList();
    room = spots.Select(outline.DepthAt).ToList();
  }

  /// <summary>
  /// Spreads all the items evenly around the whole row, the first at the top. Null when they don't fit.
  /// </summary>
  public IReadOnlyList<PlacedItem>? SpreadAround(IReadOnlyList<RegionItem> items, IReadOnlyList<PlacedItem> taken)
  {
    IReadOnlyList<double> lengths = LengthsAlong();
    double needed = items.Sum(item => 2 * item.Radius);
    List<PlacedItem> placed = new List<PlacedItem>();
    double along = 0;
    for (int index = 0; index < items.Count; index++)
    {
      PlacedItem candidate = new PlacedItem(items[index], SpotAlong(lengths, along * lengths[^1] / needed));
      if (!outline.Holds(candidate.Room) || !IsClear(candidate, taken) || !IsClear(candidate, placed))
      {
        return null;
      }

      placed.Add(candidate);
      along += items[index].Radius + items[(index + 1) % items.Count].Radius;
    }

    return placed;
  }

  /// <summary>
  /// Places as many of the items as fit, in order, together in the middle of the row.
  /// </summary>
  public IReadOnlyList<PlacedItem> FillFromMiddle(IReadOnlyList<RegionItem> items, IReadOnlyList<PlacedItem> taken)
  {
    IReadOnlyList<PlacedItem> packed = FillFrom(0, items, taken, out int first, out int last);
    if (packed.Count == 0)
    {
      return packed;
    }

    int end = last;
    while (end + 1 < spots.Count && IsFree(end + 1, packed[^1].Item, taken))
    {
      end++;
    }

    int start = first + ((end - last) / 2);
    IReadOnlyList<PlacedItem> centered = FillFrom(start, items, taken, out _, out _);

    return centered.Count == packed.Count ? centered : packed;
  }

  private IReadOnlyList<PlacedItem> FillFrom(int start, IReadOnlyList<RegionItem> items, IReadOnlyList<PlacedItem> taken, out int first, out int last)
  {
    List<PlacedItem> placed = new List<PlacedItem>();
    first = start;
    last = start;
    for (int spot = start; spot < spots.Count && placed.Count < items.Count; spot++)
    {
      PlacedItem candidate = new PlacedItem(items[placed.Count], spots[spot]);
      if (candidate.Item.Radius > depth + RegionGeometry.Tolerance)
      {
        break;
      }

      if (!IsFree(spot, candidate.Item, taken) || !IsClear(candidate, placed))
      {
        continue;
      }

      if (placed.Count == 0)
      {
        first = spot;
      }

      placed.Add(candidate);
      last = spot;
    }

    return placed;
  }

  private bool IsFree(int spot, RegionItem item, IReadOnlyList<PlacedItem> taken)
  {
    bool isInside = room[spot] >= item.Radius - RegionGeometry.Tolerance;

    return isInside && IsClear(new PlacedItem(item, spots[spot]), taken);
  }

  private static bool IsClear(PlacedItem candidate, IReadOnlyList<PlacedItem> taken)
  {
    return taken.All(other => !other.Room.Overlaps(candidate.Room));
  }

  private IReadOnlyList<double> LengthsAlong()
  {
    List<double> lengths = new List<double> { 0 };
    for (int index = 1; index < spots.Count; index++)
    {
      lengths.Add(lengths[^1] + Point.Distance(spots[index - 1], spots[index]));
    }

    return lengths;
  }

  private Point SpotAlong(IReadOnlyList<double> lengths, double length)
  {
    int next = 1;
    while (next < lengths.Count - 1 && lengths[next] < length)
    {
      next++;
    }

    double step = lengths[next] - lengths[next - 1];
    double part = step > 0 ? (length - lengths[next - 1]) / step : 0;

    return spots[next - 1] + ((spots[next] - spots[next - 1]) * part);
  }
}
