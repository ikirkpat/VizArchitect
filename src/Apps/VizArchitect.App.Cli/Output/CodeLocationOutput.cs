namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What <c>code-location show</c> prints.
/// </summary>
/// <param name="InUse">The code location in use, as a full path, if there's one.</param>
/// <param name="Machine">The code location kept on this machine only, if set.</param>
/// <param name="Shared">The code location shared with the system, relative to its folder, if set.</param>
/// <param name="Picked">Which one this machine picked: <c>machine</c> or <c>shared</c>, if either.</param>
public sealed record CodeLocationOutput(string? InUse, string? Machine, string? Shared, string? Picked);
