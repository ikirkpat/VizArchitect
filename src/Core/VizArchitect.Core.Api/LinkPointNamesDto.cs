namespace VizArchitect.Core.Api;

/// <summary>
/// The names of the two points a saved link joins, for saying which link a line shows.
/// </summary>
/// <param name="SourcePointName">The source point's name, such as "source reference".</param>
/// <param name="TargetPointName">The target point's name, such as "source code".</param>
public sealed record LinkPointNamesDto(string SourcePointName, string TargetPointName);
