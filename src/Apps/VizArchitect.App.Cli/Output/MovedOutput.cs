namespace VizArchitect.App.Cli.Output;

/// <summary>
/// The result of <c>code move</c>: the moved item's box, the build-unit links the move
/// changed, and the nodes that left their regions.
/// </summary>
/// <param name="Box">The item's box, on the level that shows it in its new place; null if no level shows it.</param>
/// <param name="AddedLinks">The "package reference" links the move added between build units.</param>
/// <param name="UnusedLinks">The saved "package reference" links no code uses after the move.</param>
/// <param name="RemovedUnusedLinks">Whether the move removed the unused links.</param>
/// <param name="DroppedPlacements">The nodes the move took out of their regions.</param>
public sealed record MovedOutput(
  BoxOutput? Box,
  IReadOnlyList<LinkOutput> AddedLinks,
  IReadOnlyList<LinkOutput> UnusedLinks,
  bool RemovedUnusedLinks,
  IReadOnlyList<DroppedPlacementOutput> DroppedPlacements);
