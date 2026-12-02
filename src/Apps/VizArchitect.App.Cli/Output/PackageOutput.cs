namespace VizArchitect.App.Cli.Output;

/// <summary>
/// One external package the system's code uses.
/// </summary>
/// <param name="Key">Its key, <c>&lt;name&gt;@&lt;version&gt;</c>, as <c>package edit</c> and <c>package:</c> boxes take it.</param>
/// <param name="Name">Its name.</param>
/// <param name="Version">Its version.</param>
/// <param name="PlanStatus">Its statuses under the plan the command ran under, in lower case; left out with no plan.</param>
/// <param name="PlanProblem">Why its change in the plan no longer lines up, if it doesn't; left out otherwise.</param>
public sealed record PackageOutput(string Key, string Name, string Version, IReadOnlyList<string>? PlanStatus = null, string? PlanProblem = null);
