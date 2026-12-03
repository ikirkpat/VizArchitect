namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What <c>package-group list</c> prints.
/// </summary>
/// <param name="PackageGroups">Every package group, in the order they were made.</param>
public sealed record PackageGroupListOutput(IReadOnlyList<PackageGroupOutput> PackageGroups);
