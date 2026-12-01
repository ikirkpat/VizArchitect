namespace VizArchitect.App.Cli.Output;

/// <summary>
/// A saved link, as a command prints it. Its ends are written as <c>link add</c> takes them.
/// </summary>
/// <param name="Source">The item it starts at.</param>
/// <param name="SourcePoint">The ID of the source integration point.</param>
/// <param name="Target">The item it ends at.</param>
/// <param name="TargetPoint">The ID of the target integration point.</param>
/// <param name="Pattern">The name of the integration pattern it follows.</param>
/// <param name="PatternId">The ID of that pattern.</param>
/// <param name="IsFromCode">Whether it was found in code, rather than made by hand.</param>
public sealed record LinkOutput(
  string Source,
  string SourcePoint,
  string Target,
  string TargetPoint,
  string Pattern,
  string PatternId,
  bool IsFromCode);
