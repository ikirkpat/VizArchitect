namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What <c>component list</c> prints.
/// </summary>
/// <param name="Components">Every component, in the system's order.</param>
public sealed record ComponentsOutput(IReadOnlyList<ComponentOutput> Components);
