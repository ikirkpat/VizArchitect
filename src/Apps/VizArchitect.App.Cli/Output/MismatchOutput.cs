namespace VizArchitect.App.Cli.Output;

/// <summary>
/// Why a line's far end wasn't found: the other build unit's code is out of date.
/// </summary>
/// <param name="BuildUnit">The other build unit.</param>
/// <param name="BuildUnitName">Its name.</param>
/// <param name="LastGeneratedAt">When its code was last read, if ever.</param>
public sealed record MismatchOutput(string BuildUnit, string BuildUnitName, DateTimeOffset? LastGeneratedAt);
