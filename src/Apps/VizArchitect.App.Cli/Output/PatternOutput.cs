namespace VizArchitect.App.Cli.Output;

/// <summary>
/// One built-in integration pattern.
/// </summary>
/// <param name="Id">Its ID, as <c>link add --pattern</c> takes it.</param>
/// <param name="Name">Its name.</param>
public sealed record PatternOutput(string Id, string Name);
