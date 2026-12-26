using Avalonia;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Where a region and everything in it goes on the map, by box key.
/// </summary>
/// <param name="Outlines">Each region's outline.</param>
/// <param name="Names">Where each region's name goes.</param>
/// <param name="Boxes">Where each node goes.</param>
/// <param name="Needs">What the parts of each divided region asked for.</param>
public sealed record RegionPlacements(
  IReadOnlyDictionary<string, RegionOutline> Outlines,
  IReadOnlyDictionary<string, Rect> Names,
  IReadOnlyDictionary<string, Rect> Boxes,
  IReadOnlyDictionary<string, DivisionNeeds> Needs);
