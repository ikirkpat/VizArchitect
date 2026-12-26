using Avalonia;
using Avalonia.Media;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// The regions on the map: each one's outline with a hint of its color behind it, a dashed border
/// and its name. They're drawn before the lines and the other boxes, outermost first, so nothing in
/// a region is hidden by it.
/// </summary>
public sealed partial class MapCanvas
{
  // Between a region's name and its +/− toggle.
  private const double RegionToggleGap = 6;

  /// <summary>
  /// Where a region's name is drawn, with its +/− toggle after it, in map units, or null when it isn't a
  /// region on the level.
  /// </summary>
  public Rect? RegionNameSpotOf(string boxKey)
  {
    SyncPlacements();
    return current.Placements.Regions.Names.TryGetValue(boxKey, out Rect name) ? name : null;
  }

  /// <summary>
  /// A region's outline on the map, or null when it isn't a region on the level.
  /// </summary>
  public RegionOutline? RegionOutlineOf(string boxKey)
  {
    SyncPlacements();
    return current.Placements.Regions.Outlines.GetValueOrDefault(boxKey);
  }

  /// <summary>
  /// How a hollow region's middle is outlined now: picked out while a region that would go in it, or
  /// can't, is dragged over it.
  /// </summary>
  public BoxLook MiddleLookOf(string boxKey)
  {
    if (regionDrop?.Place != RegionDropPlace.Middle || regionDrop.RegionKey != boxKey)
    {
      return BoxLook.Normal;
    }

    return Level?.IsMiddleRefused(boxKey) == true ? BoxLook.NotAllowed : BoxLook.DropTarget;
  }

  private void DrawRegions(DrawingContext context)
  {
    foreach (MapBoxViewModel region in AllCurrentBoxes().Where(box => box.IsRegion))
    {
      DrawRegion(context, region);
    }
  }

  private void DrawRegion(DrawingContext context, MapBoxViewModel region)
  {
    if (RegionNameSpotOf(region.Key) is not Rect nameSpot)
    {
      return;
    }

    RegionOutline outline = current.Placements.Regions.Outlines[region.Key];
    BoxLook look = LookOf(region.Key, region);
    Pen border = new Pen(RegionBorderOf(region, look), BorderThicknessOf(look), BorderDashesOf(region));
    context.DrawGeometry(ContentFillOf(region), border, GeometryOf(outline));
    BoxLook middleLook = MiddleLookOf(region.Key);
    if (middleLook != BoxLook.Normal && outline.MiddleOutline is RegionOutline middle)
    {
      Pen middleBorder = new Pen(BorderOf(middleLook), BorderThicknessOf(middleLook));
      context.DrawGeometry(null, middleBorder, GeometryOf(middle));
    }

    FormattedText name = RegionNameText(region);
    Size whole = RegionNameSizeOf(region);
    Point origin = nameSpot.Center - new Vector(whole.Width / 2, name.Height / 2);
    context.DrawText(name, origin);
    DrawToggle(context, region);
  }

  // A region's own color, unless the open plan changes it, or it's selected or a link's target.
  private static IBrush RegionBorderOf(MapBoxViewModel region, BoxLook look)
  {
    if (look != BoxLook.Normal)
    {
      return BorderOf(look);
    }

    return PlanBrushes.BorderOf(region.PlanLook) ?? RegionToneOf(region);
  }

  private static IBrush RegionToneOf(MapBoxViewModel region)
  {
    Color tone = RegionTones.BorderOf(region.RegionLook!.Color);
    return new SolidColorBrush(tone);
  }

  private static IBrush RegionFillOf(MapBoxViewModel region)
  {
    Color fill = RegionTones.FillOf(region.RegionLook!.Color);
    return new SolidColorBrush(fill);
  }

  private static FormattedText RegionNameText(MapBoxViewModel region) => LineText(region.Name, FontSize, RegionToneOf(region));

  private static Size RegionNameSizeOf(MapBoxViewModel region)
  {
    FormattedText name = RegionNameText(region);
    if (!region.HasToggle)
    {
      return new Size(name.WidthIncludingTrailingWhitespace, name.Height);
    }

    double width = name.WidthIncludingTrailingWhitespace + RegionToggleGap + ToggleSize;
    return new Size(width, Math.Max(name.Height, ToggleSize));
  }

  private Rect? RegionToggleSpotOf(MapBoxViewModel region)
  {
    if (RegionNameSpotOf(region.Key) is not Rect nameSpot)
    {
      return null;
    }

    double left = nameSpot.Center.X + (RegionNameSizeOf(region).Width / 2) - ToggleSize;
    return new Rect(left, nameSpot.Center.Y - (ToggleSize / 2), ToggleSize, ToggleSize);
  }

  // Even-odd filling leaves a hollow region's middle empty: a spot inside both edges isn't filled.
  private static Geometry GeometryOf(RegionOutline outline)
  {
    StreamGeometry geometry = new StreamGeometry();
    using (StreamGeometryContext edges = geometry.Open())
    {
      edges.SetFillRule(FillRule.EvenOdd);
      foreach (IReadOnlyList<Point> edge in outline.Edges())
      {
        edges.BeginFigure(edge[0], true);
        foreach (Point corner in edge.Skip(1))
        {
          edges.LineTo(corner);
        }

        edges.EndFigure(true);
      }
    }

    return geometry;
  }
}
