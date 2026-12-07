namespace VizArchitect.App.Cli.Output;

/// <summary>
/// The copy <c>plan copy</c> made.
/// </summary>
/// <param name="Id">The plan's ID, the same as the original's.</param>
/// <param name="Title">The plan's title.</param>
/// <param name="File">The full path of the copy.</param>
/// <param name="SystemFile">The full path of the system file the copy names.</param>
public sealed record CopiedPlanOutput(string Id, string Title, string File, string SystemFile);
