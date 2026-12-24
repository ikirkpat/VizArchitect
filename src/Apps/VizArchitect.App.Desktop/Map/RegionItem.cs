using Avalonia;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Something to find a spot for in a region: its name, a node, or a free nested region.
/// </summary>
/// <param name="Size">How wide and high it's drawn, around its center.</param>
/// <param name="Corners">The corners of what's drawn, measured from its center.</param>
/// <param name="BoxKey">The node's box key; null for a name or a region.</param>
/// <param name="Region">The nested region, laid out around (0, 0); null for a name or a node.</param>
public sealed record RegionItem(Size Size, IReadOnlyList<Point> Corners, string? BoxKey, FittedRegion? Region)
{
  /// <summary>The gap between two items side by side in a region that isn't turned.</summary>
  public const double Spacing = 30;

  private const double GapWhenTurned = 6;

  /// <summary>The room it needs around its center at any angle, with a gap to what's next to it.</summary>
  public double Radius { get; } = Corners.Max(corner => ((Vector)corner).Length) + GapWhenTurned;

  /// <summary>A region's name.</summary>
  public static RegionItem ForName(Size size) => new RegionItem(size, CornersOf(size), null, null);

  /// <summary>A node.</summary>
  public static RegionItem ForBox(LayoutBox box) => new RegionItem(box.Size, CornersOf(box.Size), box.Key, null);

  /// <summary>A free nested region, turned as it is within the region around it.</summary>
  public static RegionItem ForRegion(FittedRegion region)
  {
    RegionOutline outline = region.Outline.At(new RegionPose(new Point(0, 0), region.Region.Rotation));
    IReadOnlyList<Point> corners = outline.OuterCorners();
    double width = 2 * corners.Max(corner => Math.Abs(corner.X));
    double height = 2 * corners.Max(corner => Math.Abs(corner.Y));

    return new RegionItem(new Size(width, height), corners, null, region);
  }

  /// <summary>
  /// The room it needs side by side with others: the same at any angle when the region is turned, or just
  /// around what's drawn when it isn't.
  /// </summary>
  public Size CellFor(bool isTurned)
  {
    return isTurned ? new Size(2 * Radius, 2 * Radius) : new Size(Size.Width + Spacing, Size.Height + Spacing);
  }

  private static IReadOnlyList<Point> CornersOf(Size size)
  {
    double right = size.Width / 2;
    double down = size.Height / 2;

    return new[] { new Point(-right, -down), new Point(right, -down), new Point(right, down), new Point(-right, down) };
  }
}
