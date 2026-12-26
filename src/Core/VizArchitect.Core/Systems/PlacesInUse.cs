namespace VizArchitect.Core.Systems;

/// <summary>
/// The nodes and map levels regions name that are on this machine, so a refresh can tell what it took
/// away from what was never here.
/// </summary>
/// <param name="Nodes">The placed nodes that are here.</param>
/// <param name="Levels">The levels regions are arranged on or were last changed on that are here.</param>
public sealed record PlacesInUse(IReadOnlySet<PlacedNode> Nodes, IReadOnlySet<MapLevelKey> Levels);
