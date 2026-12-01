namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What <c>external-system list</c> prints.
/// </summary>
/// <param name="ExternalSystems">Every external system, in the system's order.</param>
public sealed record ExternalSystemsOutput(IReadOnlyList<ExternalSystemOutput> ExternalSystems);
