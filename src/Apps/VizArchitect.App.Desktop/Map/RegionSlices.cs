namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// A region cut into sub-regions.
/// </summary>
/// <param name="Slices">The sub-regions' outlines, in order; none when the region has to grow first.</param>
/// <param name="Free">What's left of the region after them; null when nothing is.</param>
/// <param name="NeededArea">The least area the region needs for everything to fit.</param>
/// <param name="GrowBy">How many times wider and higher the region has to be for everything to fit; 1 when it fits.</param>
public sealed record RegionSlices(IReadOnlyList<RegionOutline> Slices, RegionOutline? Free, double NeededArea, double GrowBy);
