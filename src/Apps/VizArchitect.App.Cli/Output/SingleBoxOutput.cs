namespace VizArchitect.App.Cli.Output;

/// <summary>
/// The result of a command that changes one code item in a plan.
/// </summary>
/// <param name="Box">The item's box, on the level that shows it; null if no level shows it.</param>
public sealed record SingleBoxOutput(BoxOutput? Box);
