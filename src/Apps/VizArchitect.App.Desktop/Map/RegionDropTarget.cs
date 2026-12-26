namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Where dragged boxes would go: in a region, in its middle, to a new place among its sub-regions, or out
/// of the region they're in.
/// </summary>
/// <param name="RegionKey">The key of the region's box; null to leave their region.</param>
/// <param name="Place">What part of the region.</param>
/// <param name="AfterKey">For a new place among sub-regions, the key of the one to go after; null to go first.</param>
public sealed record RegionDropTarget(string? RegionKey, RegionDropPlace Place = RegionDropPlace.Inside, string? AfterKey = null);
