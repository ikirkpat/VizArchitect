namespace VizArchitect.App.Cli.Output;

/// <summary>
/// One field of a command's result, as <c>describe</c> lists it.
/// </summary>
/// <param name="Name">Its path in the result, such as <c>components.id</c>.</param>
/// <param name="Meaning">What it holds.</param>
public sealed record FieldOutput(string Name, string Meaning);
