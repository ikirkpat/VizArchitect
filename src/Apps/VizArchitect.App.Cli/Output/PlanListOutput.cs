namespace VizArchitect.App.Cli.Output;

/// <summary>
/// One of the system's plans, as <c>plan list</c> lists them.
/// </summary>
/// <param name="Id">Its ID, to pass to the <c>plan</c> commands or <c>--plan</c>.</param>
/// <param name="Title">Its title.</param>
/// <param name="File">The full path of its file; left out before the system's first save.</param>
/// <param name="Recent">Whether it's a plan file outside the plans folder, on this machine's recent list.</param>
public sealed record PlanListOutput(string Id, string Title, string? File, bool Recent);
