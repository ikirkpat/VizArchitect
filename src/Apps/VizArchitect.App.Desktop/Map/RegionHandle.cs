namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// A spot on a selected region that can be dragged.
/// </summary>
/// <param name="Part">What's dragged.</param>
/// <param name="MovesWidth">For an edge, whether dragging it changes the width.</param>
/// <param name="MovesHeight">For an edge, whether dragging it changes the height.</param>
/// <param name="Border">For a border, the place in the order of the sub-region that ends there.</param>
public sealed record RegionHandle(RegionHandlePart Part, bool MovesWidth = false, bool MovesHeight = false, int Border = 0);
