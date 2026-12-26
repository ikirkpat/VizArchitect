using Avalonia;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Finds a spot for everything in a region, and the smallest outline that holds it. Names and nodes stay
/// upright however a region is turned. In a slice, a band or a turned region, room is measured with circles,
/// so turning it further never changes its size. A solid region that isn't turned is packed tightly.
/// </summary>
public static class RegionLayout
{
  private const double SmallestNeed = 0.6;
  private const double LeastGrowth = 1.01;
  private const double FullTurn = 360;
  private const double NeedStep = 1.08;
  private const int MostNeedSteps = 60;

  /// <summary>
  /// Works out where a region and everything in it goes on the map.
  /// </summary>
  /// <param name="region">The region. Its rotation counts; its offset doesn't.</param>
  /// <param name="center">Its center on the map.</param>
  public static RegionPlacements PlaceContents(RegionToPlace region, Point center)
  {
    Dictionary<string, RegionOutline> outlines = new Dictionary<string, RegionOutline>();
    Dictionary<string, Rect> names = new Dictionary<string, Rect>();
    Dictionary<string, Rect> boxes = new Dictionary<string, Rect>();
    Dictionary<string, DivisionNeeds> needs = new Dictionary<string, DivisionNeeds>();
    AddToMap(Fit(region, 0), new[] { new RegionPose(center, region.Rotation) }, outlines, names, boxes, needs);

    return new RegionPlacements(outlines, names, boxes, needs);
  }

  /// <summary>
  /// Whether a region, and everything in it, needs the same room at two angles. What's upright on the map is
  /// packed tighter than what's turned, so it doesn't when either angle leaves something upright.
  /// </summary>
  /// <param name="region">The region at one angle.</param>
  /// <param name="turned">The same region at the other.</param>
  public static bool NeedSameRoom(RegionToPlace region, RegionToPlace turned)
  {
    return AreTurned(region, 0).SequenceEqual(AreTurned(turned, 0));
  }

  // Whether each region in a region is turned on the map, itself first.
  private static IEnumerable<bool> AreTurned(RegionToPlace region, double turnAround)
  {
    double turn = turnAround + region.Rotation;
    IEnumerable<RegionToPlace> middle = region.Middle is null ? Array.Empty<RegionToPlace>() : new[] { region.Middle };

    return region.FreeRegions
      .Concat(region.Divisions)
      .Concat(middle)
      .SelectMany(inside => AreTurned(inside, turn))
      .Prepend(IsTurnedBy(turn));
  }

  private static bool IsTurnedBy(double turn) => turn % FullTurn != 0;

  private static void AddToMap(
    FittedRegion fitted,
    IReadOnlyList<RegionPose> poses,
    Dictionary<string, RegionOutline> outlines,
    Dictionary<string, Rect> names,
    Dictionary<string, Rect> boxes,
    Dictionary<string, DivisionNeeds> needs)
  {
    RegionPose pose = RegionGeometry.PlaceOnMap(new RegionPose(new Point(0, 0), 0), poses);
    outlines[fitted.Region.Key] = fitted.Outline.At(pose);
    if (fitted.Needs is not null)
    {
      needs[fitted.Region.Key] = fitted.Needs;
    }

    foreach (PlacedItem placed in fitted.Items)
    {
      RegionItem item = placed.Item;
      Point spot = RegionGeometry.PlaceOnMap(new RegionPose(placed.Center, 0), poses).Center;
      Rect rect = new Rect(spot.X - (item.Size.Width / 2), spot.Y - (item.Size.Height / 2), item.Size.Width, item.Size.Height);
      if (item.Region is not null)
      {
        RegionPose nested = new RegionPose(placed.Center, item.Region.Region.Rotation);
        AddToMap(item.Region, poses.Append(nested).ToList(), outlines, names, boxes, needs);
      }
      else if (item.BoxKey is not null)
      {
        boxes[item.BoxKey] = rect;
      }
      else
      {
        names[fitted.Region.Key] = rect;
      }
    }

    foreach (FittedRegion division in fitted.Divisions)
    {
      RegionPose part = new RegionPose(division.Offset, 0);
      AddToMap(division, poses.Append(part).ToList(), outlines, names, boxes, needs);
    }

    if (fitted.Middle is not null)
    {
      RegionPose middle = new RegionPose(new Point(0, 0), fitted.Middle.Region.Rotation);
      AddToMap(fitted.Middle, poses.Append(middle).ToList(), outlines, names, boxes, needs);
    }
  }

  // Sizes the region with every layer in its middle, then fills each layer.
  // The turn is how far the region around it is turned on the map.
  private static FittedRegion Fit(RegionToPlace region, double turnAround)
  {
    List<Contents> layers = new List<Contents>();
    double turn = turnAround;
    for (RegionToPlace? layer = region; layer is not null; layer = layer.Middle)
    {
      turn += layer.Rotation;
      layers.Insert(0, Contents.Of(layer, turn));
    }

    List<OnionLayer> sizes = new List<OnionLayer>();
    foreach (Contents layer in layers)
    {
      double rotation = ReferenceEquals(layer.Region, region) ? 0 : layer.Region.Rotation;
      sizes.Add(LayerOf(layer, rotation));
    }

    IReadOnlyList<RegionOutline> outlines = OnionLayout.SizeLayers(sizes);

    FittedRegion? middle = null;
    for (int index = 0; index < layers.Count; index++)
    {
      RegionOutline outline = Centered(outlines[index]);
      FittedRegion filled = layers[index].Filled ?? Unfilled(layers[index], outline);
      middle = filled with { Middle = middle };
    }

    return middle!;
  }

  private static OnionLayer LayerOf(Contents contents, double rotation)
  {
    RegionToPlace region = contents.Region;

    return new OnionLayer(
      region.Shape,
      rotation,
      region.IsHollow,
      region.IsClosed ? ClosedSizeOf(contents) : StartingSizeOf(contents),
      region.IsClosed ? EmptyMiddleSizeOf(region) : region.MiddleSize,
      BandWidthOf(contents),
      outline => GrowthFor(contents, outline));
  }

  private static double GrowthFor(Contents contents, RegionOutline outline)
  {
    RegionOutline unturned = Centered(outline);
    if (Fill(contents, unturned) is FittedRegion filled)
    {
      contents.Filled = filled;

      return 1;
    }

    double needed = contents.Needs.Total;

    return Math.Max(LeastGrowth, Math.Sqrt(needed / unturned.Area));
  }

  // A closed region is the usual box size, or bigger when its name needs that. A hollow one is a thin band around
  // its middle: null for the smallest around what's in there.
  private static Size? ClosedSizeOf(Contents contents)
  {
    RegionToPlace region = contents.Region;
    if (!region.IsHollow)
    {
      return RegionOutline.GrownToHold(region.Shape, BoxPlacements.BoxSize, RoomsOf(contents, SquarestColumns(contents)));
    }

    if (region.Middle is not null || EmptyMiddleSizeOf(region) is not Size middle)
    {
      return null;
    }

    double bothSides = 2 * BandWidthOf(contents);

    return new Size(middle.Width + bothSides, middle.Height + bothSides);
  }

  // How big a region's empty middle is while it's open, so closing it leaves the middle as it was.
  private static Size? EmptyMiddleSizeOf(RegionToPlace region) => region.MiddleSize ?? (region.Size * OnionLayout.EmptyMiddleShare);

  private static double BandWidthOf(Contents contents) => 2 * contents.LargestRadius;

  // The size to try first. A solid region that isn't divided gets the size it needs right away.
  private static Size? StartingSizeOf(Contents contents)
  {
    RegionToPlace region = contents.Region;
    if (region.IsHollow)
    {
      return region.Size;
    }

    if (contents.Divisions.Count > 0)
    {
      return region.Size ?? SmallestDividedSize(contents);
    }

    if (region.Size is null)
    {
      return RegionOutline.SmallestAround(region.Shape, RoomsOf(contents, SquarestColumns(contents)));
    }

    return ColumnChoices(contents)
      .Select(columns => RegionOutline.GrownToHold(region.Shape, region.Size.Value, RoomsOf(contents, columns)))
      .MinBy(size => size.Width * size.Height);
  }

  // A rectangle's lines are as wide as the widest. Other shapes start from the area needed.
  private static Size SmallestDividedSize(Contents contents)
  {
    if (contents.Region.Shape != RegionShape.Rectangle)
    {
      double side = Math.Sqrt(contents.Needs.Total);

      return new Size(side, side);
    }

    List<Size> parts = contents.Divisions.Select(SmallestPartSize).Append(SmallestOwnSize(contents)).ToList();
    List<Size[]> lines = parts.Chunk(RegionSlicer.PartsInLine).ToList();
    double width = lines.Max(line => line.Sum(part => part.Width));
    double height = lines.Sum(line => line.Max(part => part.Height));
    List<double> areas = lines.SelectMany(line => AreasInLine(line, width)).ToList();
    foreach ((Contents division, double area) in contents.Divisions.Zip(areas))
    {
      division.Needs.Raise(area);
    }

    contents.Needs.RaiseOwn(areas[^1]);

    return new Size(width, height);
  }

  // The area of each part when they fill a line, each as high as the highest.
  private static IEnumerable<double> AreasInLine(IReadOnlyList<Size> line, double width)
  {
    double height = line.Max(part => part.Height);
    double needed = line.Sum(part => part.Width);

    return line.Select(part => height * width * part.Width / needed);
  }

  private static Size SmallestPartSize(Contents contents)
  {
    return contents.Divisions.Count > 0 ? SmallestDividedSize(contents) : SmallestOwnSize(contents);
  }

  private static Size SmallestOwnSize(Contents contents)
  {
    return RegionOutline.SmallestAround(RegionShape.Rectangle, RoomsOf(contents, SquarestColumns(contents)));
  }

  private static IReadOnlyList<LayoutCircle> RoomsOf(Contents contents, int columns)
  {
    return GridOf(contents, columns)
      .Concat(contents.Fixed)
      .SelectMany(placed => placed.RoomToHold(contents.IsTurned))
      .ToList();
  }

  // Finds a spot for everything in an outline; null when it doesn't all fit.
  private static FittedRegion? Fill(Contents contents, RegionOutline outline)
  {
    if (contents.Fixed.Any(placed => !IsHeld(contents, outline, placed)))
    {
      return null;
    }

    if (contents.Divisions.Count > 0)
    {
      return FillDivided(contents, outline);
    }

    IReadOnlyList<PlacedItem>? items = FillUndivided(contents, outline);

    return items is null ? null : new FittedRegion(contents.Region, new Point(0, 0), outline, items, Array.Empty<FittedRegion>(), null);
  }

  private static IReadOnlyList<PlacedItem>? FillUndivided(Contents contents, RegionOutline outline)
  {
    if (!outline.IsWhole)
    {
      return FillSlice(contents, outline);
    }

    return outline.IsHollow ? FillBand(contents, outline) : FillSolid(contents, outline);
  }

  // Cuts it into sub-regions, giving more room to the ones whose contents don't fit yet.
  private static FittedRegion? FillDivided(Contents contents, RegionOutline outline)
  {
    AreaNeeds needs = contents.Needs;
    for (int step = 0; step < MostNeedSteps; step++)
    {
      List<SliceNeed> order = contents.Divisions.Select(NeedOf).ToList();
      RegionSlices slices = RegionSlicer.SlicesOf(outline, order, needs.Own);
      if (slices.GrowBy > 1)
      {
        needs.Raise(slices.NeededArea);

        return null;
      }

      List<FittedRegion> filled = new List<FittedRegion>();
      foreach ((Contents division, RegionOutline slice) in contents.Divisions.Zip(slices.Slices))
      {
        FittedRegion? fitted = Fill(division, Centered(slice));
        if (fitted is null)
        {
          division.Needs.Raise(slice.Area * NeedStep);
        }
        else
        {
          filled.Add(fitted with { Offset = slice.Pose.Center });
        }
      }

      IReadOnlyList<PlacedItem>? free = slices.Free is null ? null : FillFreeSpace(contents, slices.Free);
      if (free is null)
      {
        needs.RaiseOwn((slices.Free?.Area ?? needs.Own) * NeedStep);
      }
      else if (filled.Count == contents.Divisions.Count)
      {
        List<string> keys = contents.Divisions.Select(division => division.Region.Key).ToList();

        return new FittedRegion(contents.Region, new Point(0, 0), outline, free, filled, null, new DivisionNeeds(keys, order, needs.Own));
      }
    }

    return null;
  }

  // A closed sub-region takes only the room for its name, whatever its share is.
  private static SliceNeed NeedOf(Contents division)
  {
    double? share = division.Region.IsClosed ? null : division.Region.Share;

    return new SliceNeed(share, division.Needs.Total);
  }

  // The free part of a rectangle has a center of its own, so what's already placed is measured from there.
  private static IReadOnlyList<PlacedItem>? FillFreeSpace(Contents contents, RegionOutline free)
  {
    Vector offset = (Vector)free.Pose.Center;
    List<PlacedItem> inFreeSpace = contents.Fixed.Where(placed => free.DepthAt(placed.Center) > -placed.Item.Radius).ToList();
    Contents fromFreeCenter = contents with { Fixed = inFreeSpace.Select(placed => MoveBy(placed, -offset)).ToList() };

    return FillUndivided(fromFreeCenter, Centered(free))
      ?.Select(placed => MoveBy(placed, offset))
      .Concat(contents.Fixed.Except(inFreeSpace))
      .ToList();
  }

  private static PlacedItem MoveBy(PlacedItem placed, Vector offset) => placed with { Center = placed.Center + offset };

  private static RegionOutline Centered(RegionOutline outline) => outline.At(new RegionPose(new Point(0, 0), 0));

  private static bool IsHeld(Contents contents, RegionOutline outline, PlacedItem placed)
  {
    return placed.RoomToHold(contents.IsTurned).All(outline.Holds);
  }

  // The name on top, then the rest in rows. Takes the squarest arrangement that fits.
  private static IReadOnlyList<PlacedItem>? FillSolid(Contents contents, RegionOutline outline)
  {
    foreach (int columns in ColumnChoices(contents))
    {
      IReadOnlyList<PlacedItem> grid = GridOf(contents, columns);
      if (grid.All(placed => IsHeld(contents, outline, placed)))
      {
        return grid.Concat(contents.Fixed).ToList();
      }
    }

    return null;
  }

  // Rows that follow the band, in the middle of its width, each spread around it when there's room.
  private static IReadOnlyList<PlacedItem>? FillBand(Contents contents, RegionOutline outline)
  {
    IReadOnlyList<PlacedItem>? againstEdge = FillRows(contents, outline, 0);
    if (againstEdge is null)
    {
      return null;
    }

    double used = againstEdge.Except(contents.Fixed).Max(placed => DepthOf(outline, placed) + placed.Item.Radius);
    double spare = outline.NarrowestBand() - used;

    return spare > 0 ? FillRows(contents, outline, spare / 2) ?? againstEdge : againstEdge;
  }

  // Rows that follow the outer edge, starting at the wide end. In a band's slice they're in the middle of its width.
  private static IReadOnlyList<PlacedItem>? FillSlice(Contents contents, RegionOutline outline)
  {
    return outline.IsHollow ? FillBand(contents, outline) : FillRows(contents, outline, 0);
  }

  private static IReadOnlyList<PlacedItem>? FillRows(Contents contents, RegionOutline outline, double startDepth)
  {
    List<PlacedItem> placed = contents.Fixed.ToList();
    List<RegionItem> left = contents.Items.ToList();
    double depth = startDepth;
    while (left.Count > 0)
    {
      double radius = RowRadius(left, outline);
      CurvedRow row = new CurvedRow(outline, depth + radius);
      IReadOnlyList<RegionItem> sameRow = left.TakeWhile(item => item.Radius <= radius + RegionGeometry.Tolerance).ToList();
      IReadOnlyList<PlacedItem>? spread = outline.IsWhole && sameRow.Count == left.Count ? row.SpreadAround(sameRow, placed) : null;
      IReadOnlyList<PlacedItem> filled = spread ?? row.FillFromMiddle(sameRow, placed);
      if (filled.Count == 0)
      {
        return null;
      }

      placed.AddRange(filled);
      left.RemoveRange(0, filled.Count);
      depth += 2 * radius;
    }

    return placed;
  }

  // All the way around a band, the name shares a row with the nodes, so the band stays thin.
  private static double RowRadius(IReadOnlyList<RegionItem> left, RegionOutline outline)
  {
    return outline.IsWhole ? left.Take(2).Max(item => item.Radius) : left[0].Radius;
  }

  private static double DepthOf(RegionOutline outline, PlacedItem placed)
  {
    double angle = ConvexPolygon.AngleOf(placed.Center);

    return Point.Distance(outline.SpotAtDepth(angle, 0), placed.Center);
  }

  private static int SquarestColumns(Contents contents)
  {
    return (int)Math.Ceiling(Math.Sqrt(Math.Max(1, contents.Items.Count - 1)));
  }

  private static IEnumerable<int> ColumnChoices(Contents contents)
  {
    int squarest = SquarestColumns(contents);

    return Enumerable.Range(1, Math.Max(1, contents.Items.Count - 1))
      .OrderBy(columns => Math.Abs(columns - squarest));
  }

  // Rows around (0, 0), or below what's already placed: the name, then this many items in each.
  private static IReadOnlyList<PlacedItem> GridOf(Contents contents, int columns)
  {
    List<IReadOnlyList<RegionItem>> rows = new List<IReadOnlyList<RegionItem>> { contents.Items.Take(1).ToList() };
    rows.AddRange(contents.Items.Skip(1).Chunk(columns));

    double height = rows.Sum(row => HeightOf(contents, row));
    double top = contents.Fixed.Count == 0 ? -height / 2 : contents.Fixed.Max(placed => placed.Center.Y + (CellOf(contents, placed.Item).Height / 2));
    List<PlacedItem> grid = new List<PlacedItem>();
    foreach (IReadOnlyList<RegionItem> row in rows)
    {
      double rowHeight = HeightOf(contents, row);
      double left = -row.Sum(item => CellOf(contents, item).Width) / 2;
      foreach (RegionItem item in row)
      {
        double width = CellOf(contents, item).Width;
        grid.Add(new PlacedItem(item, new Point(left + (width / 2), top + (rowHeight / 2))));
        left += width;
      }

      top += rowHeight;
    }

    return grid;
  }

  private static double HeightOf(Contents contents, IReadOnlyList<RegionItem> row) => row.Max(item => CellOf(contents, item).Height);

  private static Size CellOf(Contents contents, RegionItem item) => item.CellFor(contents.IsTurned);

  // Used only when an outline can't be made to hold the contents: everything goes at its name spot.
  private static FittedRegion Unfilled(Contents contents, RegionOutline outline)
  {
    List<PlacedItem> items = contents.Items.Select(item => new PlacedItem(item, outline.NameSpot)).ToList();
    List<FittedRegion> divisions = contents.Divisions.Select(division => Unfilled(division, outline)).ToList();

    return new FittedRegion(contents.Region, new Point(0, 0), outline, items.Concat(contents.Fixed).ToList(), divisions, null);
  }

  // What's in a region, measured once: its name and what needs a spot, what already has one, and its
  // sub-regions.
  private sealed record Contents(
    RegionToPlace Region,
    bool IsTurned,
    IReadOnlyList<RegionItem> Items,
    IReadOnlyList<PlacedItem> Fixed,
    IReadOnlyList<Contents> Divisions)
  {
    /// <summary>The area it needs, as far as it's known.</summary>
    public AreaNeeds Needs { get; } = new AreaNeeds(
      Items.Sum(item => 4 * item.Radius * item.Radius) * SmallestNeed,
      Divisions.Select(division => division.Needs).ToList());

    /// <summary>Everything in the smallest outline tried so far that held it; null while none did.</summary>
    public FittedRegion? Filled { get; set; }

    /// <summary>The room its largest item needs, sub-regions' items included.</summary>
    public double LargestRadius
    {
      get
      {
        double own = Items.Max(item => item.Radius);

        return Divisions.Select(division => division.LargestRadius).Append(own).Max();
      }
    }

    public static Contents Of(RegionToPlace region, double turn)
    {
      bool isTurned = IsTurnedBy(turn);
      List<RegionItem> items = new List<RegionItem> { RegionItem.ForName(region.NameSize) };
      items.AddRange(region.BoxesInside.Select(RegionItem.ForBox));
      List<PlacedItem> alreadyPlaced = new List<PlacedItem>();
      foreach (RegionToPlace nested in region.FreeRegions)
      {
        RegionItem item = RegionItem.ForRegion(Fit(nested, turn));
        if (nested.Offset is null)
        {
          items.Add(item);
        }
        else
        {
          alreadyPlaced.Add(new PlacedItem(item, nested.Offset.Value));
        }
      }

      List<Contents> divisions = region.Divisions.Select(division => Of(division, turn)).ToList();

      return new Contents(region, isTurned, items, alreadyPlaced, divisions);
    }
  }
}
