namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What a change to regions dropped along the way.
/// </summary>
/// <param name="Placements">The nodes it took out of their own regions.</param>
/// <param name="Links">The connections between regions it removed.</param>
/// <param name="Surroundings">The regions it took out of a hollow one's middle.</param>
public sealed record DroppedOutput(
  IReadOnlyList<DroppedPlacementOutput> Placements,
  IReadOnlyList<LinkOutput> Links,
  IReadOnlyList<DroppedSurroundingOutput> Surroundings);
