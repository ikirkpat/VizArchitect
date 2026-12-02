namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What <c>package add</c> and <c>package edit</c> print.
/// </summary>
/// <param name="Package">The package as the plan shows it now.</param>
public sealed record SinglePackageOutput(PackageOutput Package);
