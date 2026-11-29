namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// What one code level shows: its boxes (expanded ones holding theirs), the lines between them,
/// and the breadcrumb path down to the level.
/// </summary>
/// <param name="Boxes">The top boxes.</param>
/// <param name="Lines">The lines between shown boxes.</param>
/// <param name="Path">The way down to the level: build unit or package, then each node.</param>
public sealed record CodeMap(
  IReadOnlyList<CodeMapBox> Boxes,
  IReadOnlyList<CodeMapLine> Lines,
  IReadOnlyList<CodeCrumb> Path);
