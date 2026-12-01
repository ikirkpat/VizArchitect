namespace VizArchitect.App.Cli.Output;

/// <summary>
/// One argument or option of a command, as <c>describe</c> lists it.
/// </summary>
/// <param name="Name">Its name; an option's starts with <c>--</c>.</param>
/// <param name="IsRequired">Whether the command needs it.</param>
/// <param name="Description">What it's for.</param>
public sealed record ParameterOutput(string Name, bool IsRequired, string Description);
