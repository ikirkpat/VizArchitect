namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// One field of a command's result, and what it means, for <c>describe</c> to list.
/// </summary>
/// <param name="Name">The field's path in the result, such as <c>components.id</c>.</param>
/// <param name="Meaning">What the field holds.</param>
public sealed record ResultField(string Name, string Meaning);
