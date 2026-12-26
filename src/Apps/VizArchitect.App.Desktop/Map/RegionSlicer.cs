using Avalonia;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Cuts a region into sub-regions, in order: a solid rectangle into lines of smaller rectangles, left to
/// right, and anything else from its center, clockwise from its top (or from where it starts, when it's a
/// slice itself). It cuts by area, so equal shares look equal in any shape.
/// </summary>
public static class RegionSlicer
{
  /// <summary>How many parts of a solid rectangle go side by side before a new line starts.</summary>
  public const int PartsInLine = 3;

  // Leftover area smaller than this part of the region is rounding, not free space.
  private const double NoArea = 0.000001;

  /// <summary>
  /// Works out the sub-regions' outlines. Free space and the sub-regions without a share get what they need,
  /// and the ones with a share split the rest by their shares, none getting more than its share of the whole.
  /// When that leaves one too little, the result says how much the region has to grow.
  /// </summary>
  /// <param name="outline">The region to cut.</param>
  /// <param name="order">What each sub-region asks for, in order.</param>
  /// <param name="freeArea">The least area to leave free, after the last sub-region.</param>
  public static RegionSlices SlicesOf(RegionOutline outline, IReadOnlyList<SliceNeed> order, double freeArea)
  {
    double needed = AreaNeededFor(order, freeArea);
    if (needed > outline.Area * (1 + NoArea))
    {
      return new RegionSlices(Array.Empty<RegionOutline>(), null, needed, GrowthFor(outline, needed));
    }

    List<double> areas = AreasFor(outline.Area, order, freeArea).ToList();
    double left = outline.Area - areas.Sum();
    bool hasFreeSpace = left > outline.Area * NoArea;
    if (hasFreeSpace)
    {
      areas.Add(left);
    }

    IReadOnlyList<RegionOutline> parts = outline.IsSolidRectangle ? CutInLines(outline, areas) : CutFromCenter(outline, areas);
    RegionOutline? free = hasFreeSpace ? parts[^1] : null;

    return new RegionSlices(parts.Take(order.Count).ToList(), free, needed, 1);
  }

  /// <summary>
  /// Works out the sub-regions' shares when the border at the end of one is dragged to a map spot. That
  /// changes only that one's and the next one's; next to free space, only that one's. At the end of a full
  /// line of a rectangle, the border is the one below the line, and every one in both lines changes, in
  /// proportion. None gets less than it needs.
  /// </summary>
  /// <param name="outline">The region that's cut. Everything in it fits.</param>
  /// <param name="order">What each sub-region asks for now, in order.</param>
  /// <param name="freeArea">The least area to leave free.</param>
  /// <param name="border">The place in the order of the sub-region that ends at the border.</param>
  /// <param name="spot">Where the border is dragged to, on the map.</param>
  public static IReadOnlyList<double?> ShareAt(RegionOutline outline, IReadOnlyList<SliceNeed> order, double freeArea, int border, Point spot)
  {
    IReadOnlyList<double> areas = AreasFor(outline.Area, order, freeArea);
    IReadOnlyList<int> sizedParts = PartsSizedAt(outline, order.Count, border);
    IReadOnlyList<int> group = sizedParts.Where(index => index <= border).ToList();
    IReadOnlyList<int> next = sizedParts.Where(index => index > border).ToList();

    double before = areas.Take(group[0]).Sum();
    double groupArea = group.Sum(index => areas[index]);
    double nextArea = next.Sum(index => areas[index]);
    double room = next.Count > 0 ? groupArea + nextArea : outline.Area - before;
    double keptAfter = next.Count > 0 ? nextArea * LeastScale(next, areas, order) : freeArea;
    double least = groupArea * LeastScale(group, areas, order);
    double wanted = AreaBefore(outline, areas, border, spot) - before;
    double area = Math.Clamp(wanted, least, Math.Max(least, room - keptAfter));

    double perShare = AreaPerShare(outline.Area, order, freeArea);
    List<double?> shares = order.Select(need => need.Share).ToList();
    foreach (int index in group)
    {
      shares[index] = areas[index] * (area / groupArea) / perShare;
    }

    foreach (int index in next)
    {
      shares[index] = areas[index] * ((room - area) / nextArea) / perShare;
    }

    return shares;
  }

  /// <summary>
  /// The places in the order of the sub-regions that change when a border is dragged: the ones on both sides,
  /// or both lines when it's the border between two lines of a rectangle.
  /// </summary>
  /// <param name="outline">The region that's cut.</param>
  /// <param name="count">How many sub-regions it has.</param>
  /// <param name="border">The place in the order of the sub-region that ends at the border.</param>
  public static IReadOnlyList<int> PartsSizedAt(RegionOutline outline, int count, int border)
  {
    bool isBetweenLines = outline.IsSolidRectangle && border % PartsInLine == PartsInLine - 1;
    int groupSize = isBetweenLines ? PartsInLine : 1;
    int first = border + 1 - groupSize;
    int end = Math.Min(count, border + 1 + groupSize);

    return Enumerable.Range(first, end - first).ToList();
  }

  private static IReadOnlyList<RegionOutline> CutFromCenter(RegionOutline outline, IReadOnlyList<double> areas)
  {
    List<RegionOutline> parts = new List<RegionOutline>();
    double before = 0;
    foreach (double area in areas)
    {
      parts.Add(outline.SliceOf(before, area));
      before += area;
    }

    return parts;
  }

  private static IReadOnlyList<RegionOutline> CutInLines(RegionOutline outline, IReadOnlyList<double> areas)
  {
    List<RegionOutline> parts = new List<RegionOutline>();
    double down = 0;
    foreach (double[] line in areas.Chunk(PartsInLine))
    {
      double lineArea = line.Sum();
      double height = lineArea / outline.Area;
      RegionOutline row = outline.RowOf(down, height);
      double across = 0;
      foreach (double area in line)
      {
        parts.Add(row.ColumnOf(across, area / lineArea));
        across += area / lineArea;
      }

      down += height;
    }

    return parts;
  }

  // The area from the region's start to a border dragged to a spot.
  private static double AreaBefore(RegionOutline outline, IReadOnlyList<double> areas, int border, Point spot)
  {
    if (!outline.IsSolidRectangle)
    {
      return outline.AreaBefore(spot);
    }

    Point parts = outline.PartsBefore(spot);
    int place = border % PartsInLine;
    if (place == PartsInLine - 1)
    {
      return parts.Y * outline.Area;
    }

    double beforeLine = areas.Take(border - place).Sum();
    bool isLastLine = border - place + PartsInLine > areas.Count;
    double lineArea = isLastLine ? outline.Area - beforeLine : areas.Skip(border - place).Take(PartsInLine).Sum();

    return beforeLine + (parts.X * lineArea);
  }

  // The smallest part of its area a group can shrink to, in proportion, with each still holding what it needs.
  private static double LeastScale(IReadOnlyList<int> group, IReadOnlyList<double> areas, IReadOnlyList<SliceNeed> order)
  {
    return group.Max(index => order[index].Area / areas[index]);
  }

  private static IReadOnlyList<double> AreasFor(double area, IReadOnlyList<SliceNeed> order, double freeArea)
  {
    double shared = AreaPerShare(area, order, freeArea);

    return order.Select(need => need.Share is null ? need.Area : need.Share.Value * shared).ToList();
  }

  // The area a share of 1 stands for: the whole region's, or less when what has no share needs some of it.
  private static double AreaPerShare(double area, IReadOnlyList<SliceNeed> order, double freeArea)
  {
    double shares = order.Sum(need => need.Share ?? 0);
    if (shares == 0)
    {
      return area;
    }

    double left = area - freeArea - UnsharedArea(order);

    return Math.Min(area, left / shares);
  }

  // Big enough for what has no share, and for each share to hold what's in it.
  private static double AreaNeededFor(IReadOnlyList<SliceNeed> order, double freeArea)
  {
    double unshared = freeArea + UnsharedArea(order);
    double shares = order.Sum(need => need.Share ?? 0);
    double perShare = order
      .Where(need => need.Share is not null)
      .Select(need => need.Area / need.Share!.Value)
      .DefaultIfEmpty(0)
      .Max();

    return Math.Max(perShare, unshared + (shares * perShare));
  }

  private static double UnsharedArea(IReadOnlyList<SliceNeed> order)
  {
    return order.Where(need => need.Share is null).Sum(need => need.Area);
  }

  // Only the outer edge moves out, so a middle's area doesn't grow with it.
  private static double GrowthFor(RegionOutline outline, double needed)
  {
    double outerArea = outline.AreaWithMiddle;
    double middleArea = outerArea - outline.Area;

    return Math.Sqrt((needed + middleArea) / outerArea);
  }
}
