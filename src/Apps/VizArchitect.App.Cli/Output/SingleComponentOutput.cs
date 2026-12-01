namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What <c>component add</c> and <c>component edit</c> print.
/// </summary>
/// <param name="Component">The component as it is now.</param>
public sealed record SingleComponentOutput(ComponentOutput Component);
