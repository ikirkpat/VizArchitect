namespace VizArchitect.Core.Api;

/// <summary>
/// A "package reference" link a code item's move would add or leave unused, with its ends' names.
/// </summary>
/// <param name="Link">The link.</param>
/// <param name="SourceName">The name of the build unit it starts at.</param>
/// <param name="TargetName">The name of the build unit it ends at.</param>
public sealed record CodeMoveLinkDto(IntegrationDto Link, string SourceName, string TargetName);
