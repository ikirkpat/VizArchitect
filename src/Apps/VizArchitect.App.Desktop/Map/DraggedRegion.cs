using Avalonia;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// A region being dragged out of what holds it, with everything that goes along, where it was when the
/// drag started.
/// </summary>
/// <param name="Outlines">The outlines of it and the regions with it, by box key.</param>
/// <param name="Names">Where their names were.</param>
/// <param name="Boxes">Every box's bounds, regions included.</param>
public sealed record DraggedRegion(
  IReadOnlyDictionary<string, RegionOutline> Outlines,
  IReadOnlyDictionary<string, Rect> Names,
  IReadOnlyDictionary<string, Rect> Boxes);
