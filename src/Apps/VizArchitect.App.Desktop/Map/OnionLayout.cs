using Avalonia;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Sizes the layers of an onion so touching layers share one edge: a layer's outer edge is the inner edge
/// of the one around it, in the inner one's shape and angle.
/// </summary>
public static class OnionLayout
{
  /// <summary>How wide an empty middle is for its region's width, until the architect sizes it.</summary>
  public const double EmptyMiddleShare = 0.4;

  // The least an outline grows each time what's in it doesn't fit.
  private const double GrowthStep = 1.03;
  private const int MostGrowthSteps = 400;

  /// <summary>
  /// Works out each layer's outline around (0, 0), from the inside out. A layer that's too small for what's
  /// in it, or whose band is too thin, has its outer edge moved out, and so do the layers around it.
  /// </summary>
  /// <param name="layers">The layers, innermost first.</param>
  public static IReadOnlyList<RegionOutline> SizeLayers(IReadOnlyList<OnionLayer> layers)
  {
    List<RegionOutline> outlines = new List<RegionOutline>();
    RegionOutline? inner = null;
    for (int index = 0; index < layers.Count; index++)
    {
      double rotation = layers.Skip(index).Sum(layer => layer.Rotation);
      inner = SizeLayer(layers[index], rotation, inner);
      outlines.Add(inner);
    }

    return outlines;
  }

  // Grows it until everything fits. When a layer can't say how much it has to grow, each jump is twice the last
  // one, and then it's shrunk back to the smallest step that fits. That tries far fewer sizes than going up a
  // step at a time, which matters while a region is dragged.
  private static RegionOutline SizeLayer(OnionLayer layer, double rotation, RegionOutline? inner)
  {
    Size size = layer.StartingSize ?? SmallestAround(layer, rotation, inner);
    RegionOutline outline = OutlineOf(layer, size, rotation, inner);
    Size tooSmall = size;
    int jump = 0;
    int stepsGrown = 0;
    double growth = GrowthOf(layer, outline);
    while (growth > 1 && stepsGrown < MostGrowthSteps)
    {
      tooSmall = size;
      jump = growth > GrowthStep ? 1 : Math.Max(1, 2 * jump);
      stepsGrown += jump;
      size *= growth > GrowthStep ? growth : GrowthOver(jump);
      outline = OutlineOf(layer, size, rotation, inner);
      growth = GrowthOf(layer, outline);
    }

    return SmallestBetween(tooSmall, jump, outline, smaller => OutlineOf(layer, smaller, rotation, inner), layer);
  }

  // The outline the fewest steps up from a size that's too small. The last one tried is a whole jump up.
  private static RegionOutline SmallestBetween(Size tooSmall, int jump, RegionOutline fitting, Func<Size, RegionOutline> outlineOf, OnionLayer layer)
  {
    RegionOutline smallest = fitting;
    int low = 0;
    int high = jump;
    while (high - low > 1)
    {
      int middle = (low + high) / 2;
      RegionOutline outline = outlineOf(tooSmall * GrowthOver(middle));
      if (GrowthOf(layer, outline) > 1)
      {
        low = middle;
      }
      else
      {
        high = middle;
        smallest = outline;
      }
    }

    return smallest;
  }

  private static double GrowthOf(OnionLayer layer, RegionOutline outline)
  {
    return outline.HasBandOf(layer.BandWidth) ? layer.GrowthFor(outline) : GrowthStep;
  }

  private static double GrowthOver(int steps) => Math.Pow(GrowthStep, steps);

  // The smallest size that leaves room for the band.
  private static Size SmallestAround(OnionLayer layer, double rotation, RegionOutline? inner)
  {
    if (inner is null)
    {
      double across = 2 * layer.BandWidth / (1 - EmptyMiddleShare);

      return new Size(across, across);
    }

    List<LayoutCircle> band = inner.OuterCorners()
      .Select(corner => RegionGeometry.Turn(corner, new Point(0, 0), -rotation))
      .Select(corner => new LayoutCircle(corner, layer.BandWidth))
      .ToList();

    return RegionOutline.SmallestAround(layer.Shape, band);
  }

  private static RegionOutline OutlineOf(OnionLayer layer, Size size, double rotation, RegionOutline? inner)
  {
    Point center = new Point(0, 0);
    RegionOutline outline = RegionOutline.ForShape(layer.Shape, size, center, rotation);
    if (!layer.IsHollow)
    {
      return outline;
    }

    Size emptySize = layer.MiddleSize ?? outline.Size * EmptyMiddleShare;
    RegionOutline middle = inner ?? RegionOutline.ForShape(layer.Shape, emptySize, center, rotation);

    return outline.WithMiddle(middle);
  }
}
