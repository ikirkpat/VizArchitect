namespace VizArchitect.Core.Systems;

/// <summary>
/// A node that leaves its region because something it's inside of goes in a region.
/// </summary>
/// <param name="Region">The region it leaves.</param>
/// <param name="Node">The node.</param>
public sealed record DroppedPlacement(Region Region, PlacedNode Node);
