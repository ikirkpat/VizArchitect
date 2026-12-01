namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What <c>external-system add</c> and <c>external-system edit</c> print.
/// </summary>
/// <param name="ExternalSystem">The external system as it is now.</param>
public sealed record SingleExternalSystemOutput(ExternalSystemOutput ExternalSystem);
