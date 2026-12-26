using Avalonia;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// A drag of one of a region's handles, as it was when it started.
/// </summary>
/// <param name="Handle">What's dragged.</param>
/// <param name="ChangedKey">The box key of the region whose arrangement it changes; for a border, the divided one.</param>
/// <param name="SizesMiddle">Whether it sizes that region's middle rather than the region.</param>
/// <param name="Outline">The outline that's sized or turned; for a border, that of the divided region.</param>
/// <param name="From">Where it was grabbed, on the map.</param>
/// <param name="Needs">For a border, what the region's parts asked for.</param>
public sealed record RegionHandleDrag(
  RegionHandle Handle,
  string ChangedKey,
  bool SizesMiddle,
  RegionOutline Outline,
  Point From,
  DivisionNeeds? Needs = null);
