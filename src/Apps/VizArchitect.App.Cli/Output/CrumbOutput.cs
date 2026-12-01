namespace VizArchitect.App.Cli.Output;

/// <summary>
/// One step of the path down to a scope, as the map's breadcrumbs show it.
/// </summary>
/// <param name="Name">The step's name.</param>
/// <param name="Scope">The scope it opens, written as <c>map show --scope</c> takes it.</param>
public sealed record CrumbOutput(string Name, string Scope);
