namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// One kind of failure a command can give, and when, for <c>describe</c> to list.
/// </summary>
/// <param name="Kind">The failure's <c>error.kind</c>: one of <see cref="Output.ErrorKinds"/>.</param>
/// <param name="When">What causes it, and what to do next.</param>
public sealed record CommandFailure(string Kind, string When);
