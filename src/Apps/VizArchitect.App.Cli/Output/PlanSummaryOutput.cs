namespace VizArchitect.App.Cli.Output;

/// <summary>
/// One of the system's plans, as <c>system show</c> lists them.
/// </summary>
/// <param name="Id">Its ID, to pass to <c>--plan</c>.</param>
/// <param name="Title">Its title.</param>
public sealed record PlanSummaryOutput(string Id, string Title);
