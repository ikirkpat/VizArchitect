namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What <c>build-unit add</c> and <c>build-unit edit</c> print.
/// </summary>
/// <param name="BuildUnit">The build unit as it is now.</param>
public sealed record SingleBuildUnitOutput(BuildUnitOutput BuildUnit);
