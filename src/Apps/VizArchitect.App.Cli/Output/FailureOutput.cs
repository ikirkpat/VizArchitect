namespace VizArchitect.App.Cli.Output;

/// <summary>
/// One kind of failure a command can give, as <c>describe</c> lists it.
/// </summary>
/// <param name="Kind">Its <c>error.kind</c>: one of <see cref="ErrorKinds"/>.</param>
/// <param name="When">What causes it, and what to do next.</param>
public sealed record FailureOutput(string Kind, string When);
