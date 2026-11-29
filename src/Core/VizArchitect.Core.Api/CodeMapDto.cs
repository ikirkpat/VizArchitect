namespace VizArchitect.Core.Api;

/// <summary>
/// What one code level shows: its boxes, and the breadcrumb path down to it.
/// </summary>
/// <param name="Boxes">The top boxes; expanded ones hold theirs.</param>
/// <param name="Path">The way down to the level, in the system's grouping: build unit or package, then each node.</param>
public sealed record CodeMapDto(
  IReadOnlyList<CodeBoxDto> Boxes,
  IReadOnlyList<CodeCrumbDto> Path);
