namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What <c>build-unit move</c> prints.
/// </summary>
/// <param name="BuildUnit">The build unit as it is now.</param>
/// <param name="DroppedPlacements">The nodes the move took out of their regions.</param>
public sealed record MovedBuildUnitOutput(BuildUnitOutput BuildUnit, IReadOnlyList<DroppedPlacementOutput> DroppedPlacements);
