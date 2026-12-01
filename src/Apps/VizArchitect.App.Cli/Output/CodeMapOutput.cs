namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What <c>map show</c> prints: one map level.
/// </summary>
/// <param name="Scope">The scope shown.</param>
/// <param name="Path">The steps down to it.</param>
/// <param name="Boxes">The boxes on it.</param>
/// <param name="Lines">The lines between them.</param>
public sealed record CodeMapOutput(
  string Scope,
  IReadOnlyList<CrumbOutput> Path,
  IReadOnlyList<BoxOutput> Boxes,
  IReadOnlyList<LineOutput> Lines);
