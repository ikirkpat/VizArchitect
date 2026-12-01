namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What <c>man --json</c> prints.
/// </summary>
/// <param name="Page">The man page's roff text.</param>
public sealed record ManPageOutput(string Page);
