using Avalonia;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// A comment marker on the map: a circle on the box or line its threads are anchored to, or the
/// one pinned to the map's corner for a scope's inside threads.
/// </summary>
/// <param name="AnchorKey">The box's key, the line's anchor key, or <see cref="CommentMarkerLayout.InsideAnchorKey"/>.</param>
/// <param name="Spot">The marker's center, in map units.</param>
/// <param name="ThreadIds">The threads it holds, oldest first.</param>
/// <param name="IsInside">Whether it holds the inside threads, pinned to the map's corner.</param>
public sealed record CommentMarker(string AnchorKey, Point Spot, IReadOnlyList<string> ThreadIds, bool IsInside = false)
{
  /// <summary>How many threads it holds, shown on it.</summary>
  public int Count => ThreadIds.Count;
}
