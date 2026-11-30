namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Boxes <see cref="GroupLayout"/> lays out together, in order, apart from the group before them.
/// </summary>
/// <param name="Boxes">The group's boxes, in the order they're laid out.</param>
/// <param name="GapBefore">The room left between the group before and this one; unused for the first.</param>
public sealed record LayoutGroup(IReadOnlyList<LayoutBox> Boxes, double GapBefore);
