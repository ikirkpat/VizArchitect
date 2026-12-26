using Avalonia;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// A region to lay out, with everything in it.
/// </summary>
/// <param name="Key">The region's box key.</param>
/// <param name="Shape">Its shape. A sub-region's isn't used, since it gets its shape from the region it divides.</param>
/// <param name="NameSize">The size of its name as drawn.</param>
/// <param name="IsHollow">Whether it has a middle.</param>
/// <param name="Size">The size the architect gave it; null to fit its contents.</param>
/// <param name="MiddleSize">The size the architect gave its middle; null for a small one, or to fit what's in it.</param>
/// <param name="Offset">Its center, measured from the center of the region it's nested in; null to place it automatically.</param>
/// <param name="Rotation">How far it's turned within the region around it, in degrees, clockwise.</param>
/// <param name="Share">For a sub-region, the part of the region's area it's given, from 0 to 1; null to fit its contents.</param>
/// <param name="Boxes">The nodes placed in it.</param>
/// <param name="Regions">The free regions nested in it.</param>
/// <param name="SubRegions">Its sub-regions, in order.</param>
/// <param name="Middle">The region it surrounds.</param>
/// <param name="IsClosed">Whether only its name is shown. Its saved size and share aren't used then.</param>
public sealed record RegionToPlace(
  string Key,
  RegionShape Shape,
  Size NameSize,
  bool IsHollow = false,
  Size? Size = null,
  Size? MiddleSize = null,
  Point? Offset = null,
  double Rotation = 0,
  double? Share = null,
  IReadOnlyList<LayoutBox>? Boxes = null,
  IReadOnlyList<RegionToPlace>? Regions = null,
  IReadOnlyList<RegionToPlace>? SubRegions = null,
  RegionToPlace? Middle = null,
  bool IsClosed = false)
{
  /// <summary>The nodes placed in it; none when there aren't any.</summary>
  public IReadOnlyList<LayoutBox> BoxesInside => Boxes ?? Array.Empty<LayoutBox>();

  /// <summary>The free regions nested in it; none when there aren't any.</summary>
  public IReadOnlyList<RegionToPlace> FreeRegions => Regions ?? Array.Empty<RegionToPlace>();

  /// <summary>Its sub-regions, in order; none when it isn't divided.</summary>
  public IReadOnlyList<RegionToPlace> Divisions => SubRegions ?? Array.Empty<RegionToPlace>();
}
