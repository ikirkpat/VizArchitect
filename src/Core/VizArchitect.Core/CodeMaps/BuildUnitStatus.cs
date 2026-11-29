namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// What a build unit's box says about its generated code.
/// </summary>
/// <param name="LastGeneratedAt">When it was last generated, or null if it never was.</param>
/// <param name="CodeProblem">Why its code couldn't be read the last time it was tried, or null.</param>
/// <param name="IsMarkedNew">Whether generating added or read it along the way this session.</param>
public sealed record BuildUnitStatus(DateTimeOffset? LastGeneratedAt, string? CodeProblem, bool IsMarkedNew);
