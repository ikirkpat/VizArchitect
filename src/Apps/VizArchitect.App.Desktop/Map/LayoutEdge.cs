namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// A link between two boxes to place: the layout puts its source above its target, so links
/// between laid-out boxes point down and don't overlap each other.
/// </summary>
/// <param name="SourceKey">The key of the box the link starts at.</param>
/// <param name="TargetKey">The key of the box the link ends at.</param>
public sealed record LayoutEdge(string SourceKey, string TargetKey);
