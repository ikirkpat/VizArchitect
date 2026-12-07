namespace VizArchitect.App.Cli.Output;

/// <summary>
/// The plan <c>plan remove</c> deleted.
/// </summary>
/// <param name="Id">Its ID.</param>
/// <param name="File">The full path of the file deleted; left out before the system's first save.</param>
public sealed record RemovedPlanOutput(string Id, string? File);
