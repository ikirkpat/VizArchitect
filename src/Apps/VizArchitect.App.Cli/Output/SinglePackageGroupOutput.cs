namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What the <c>package-group</c> commands that change one group print.
/// </summary>
/// <param name="PackageGroup">The package group as it is now.</param>
public sealed record SinglePackageGroupOutput(PackageGroupOutput PackageGroup);
