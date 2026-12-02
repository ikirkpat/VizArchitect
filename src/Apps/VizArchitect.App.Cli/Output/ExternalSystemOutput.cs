namespace VizArchitect.App.Cli.Output;

/// <summary>
/// An external system, as a command prints it.
/// </summary>
/// <param name="Id">Its ID.</param>
/// <param name="Name">Its name.</param>
/// <param name="Description">Its description, if any.</param>
/// <param name="PlanStatus">Its statuses under the plan the command ran under, in lower case; left out with no plan.</param>
/// <param name="PlanProblem">Why its change in the plan no longer lines up, if it doesn't; left out otherwise.</param>
public sealed record ExternalSystemOutput(string Id, string Name, string? Description, IReadOnlyList<string>? PlanStatus = null, string? PlanProblem = null);
