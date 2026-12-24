using Avalonia;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// One layer of an onion: a region that's in another's middle, that has one in its middle, or both. A
/// region on its own is an onion of one layer.
/// </summary>
/// <param name="Shape">Its shape.</param>
/// <param name="Rotation">How far it's turned within the layer around it, in degrees, clockwise.</param>
/// <param name="IsHollow">Whether it has a middle.</param>
/// <param name="StartingSize">The size to try first; null for the smallest around what's in its middle.</param>
/// <param name="MiddleSize">The size the architect gave its middle; null for one in proportion. Only used with nothing in the middle.</param>
/// <param name="BandWidth">The least room between its middle and its outer edge.</param>
/// <param name="GrowthFor">How many times bigger an outline has to be for what's in it to fit, as a guess; 1 when it fits.</param>
public sealed record OnionLayer(
  RegionShape Shape,
  double Rotation,
  bool IsHollow,
  Size? StartingSize,
  Size? MiddleSize,
  double BandWidth,
  Func<RegionOutline, double> GrowthFor);
