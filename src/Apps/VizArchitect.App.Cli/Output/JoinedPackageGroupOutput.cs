namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What <c>package-group join</c> prints.
/// </summary>
/// <param name="PackageGroup">The package group as it is now.</param>
/// <param name="DroppedPlacements">The nodes the move took out of their regions.</param>
public sealed record JoinedPackageGroupOutput(PackageGroupOutput PackageGroup, IReadOnlyList<DroppedPlacementOutput> DroppedPlacements);
