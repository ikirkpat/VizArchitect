namespace VizArchitect.App.Cli.Output;

/// <summary>
/// One item <c>find</c> found.
/// </summary>
/// <param name="Name">Its name.</param>
/// <param name="Kind">What kind of item it is.</param>
/// <param name="Context">The names holding it, from its component down.</param>
/// <param name="Place">Where it is from the scope looked at: <c>currentLevel</c>, <c>insideCurrentLevel</c> or <c>elsewhereInSystem</c>.</param>
/// <param name="Level">The map level it's a box on, if it's on one.</param>
public sealed record FoundItemOutput(
  string Name,
  string Kind,
  IReadOnlyList<string> Context,
  string Place,
  string? Level);
