namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What <c>build-unit list</c>, <c>code generate</c> and <c>code refresh-all</c> print.
/// </summary>
/// <param name="BuildUnits">The build units, in the system's order.</param>
public sealed record BuildUnitsOutput(IReadOnlyList<BuildUnitOutput> BuildUnits);
