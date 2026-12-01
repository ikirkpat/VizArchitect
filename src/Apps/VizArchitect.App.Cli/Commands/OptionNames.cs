namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// The names of the options more than one command takes.
/// </summary>
public static class OptionNames
{
  /// <summary>A scope to look at or look from.</summary>
  public const string Scope = "--scope";

  /// <summary>An item's ID.</summary>
  public const string Id = "--id";

  /// <summary>An item's new ID.</summary>
  public const string NewId = "--new-id";

  /// <summary>An item's name.</summary>
  public const string Name = "--name";

  /// <summary>An item's description.</summary>
  public const string Description = "--description";

  /// <summary>An integration point a link starts at.</summary>
  public const string SourcePoint = "--source-point";

  /// <summary>An integration point a link ends at.</summary>
  public const string TargetPoint = "--target-point";

  /// <summary>An integration pattern.</summary>
  public const string Pattern = "--pattern";
}
