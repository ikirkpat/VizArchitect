namespace VizArchitect.App.Cli.Output;

/// <summary>
/// An external system, as a command prints it.
/// </summary>
/// <param name="Id">Its ID.</param>
/// <param name="Name">Its name.</param>
/// <param name="Description">Its description, if any.</param>
public sealed record ExternalSystemOutput(string Id, string Name, string? Description);
