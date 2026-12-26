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

  /// <summary>Lets a copy write over a file that's already there.</summary>
  public const string Overwrite = "--overwrite";

  /// <summary>An item's name.</summary>
  public const string Name = "--name";

  /// <summary>The kind of item to add.</summary>
  public const string Kind = "--kind";

  /// <summary>The item to put a new or moved item in.</summary>
  public const string Parent = "--parent";

  /// <summary>Removes the saved package references a code item's move leaves unused.</summary>
  public const string RemoveUnusedLinks = "--remove-unused-links";

  /// <summary>The code item a flow step uses.</summary>
  public const string Uses = "--uses";

  /// <summary>A flow step's condition or keyword; not <c>--text</c>, which asks for readable output.</summary>
  public const string StepText = "--step-text";

  /// <summary>Which branch of the parent step a flow step goes in.</summary>
  public const string Branch = "--branch";

  /// <summary>What an item goes after: a step in a flow, or a sub-region in its region.</summary>
  public const string After = "--after";

  /// <summary>An item's description.</summary>
  public const string Description = "--description";

  /// <summary>An integration point a link starts at.</summary>
  public const string SourcePoint = "--source-point";

  /// <summary>An integration point a link ends at.</summary>
  public const string TargetPoint = "--target-point";

  /// <summary>An integration pattern.</summary>
  public const string Pattern = "--pattern";

  /// <summary>A plan's title.</summary>
  public const string Title = "--title";

  /// <summary>A link of a plan's; repeated for several.</summary>
  public const string Link = "--link";

  /// <summary>Where a file goes: a folder, or the file itself.</summary>
  public const string Path = "--path";

  /// <summary>An external package's name; repeated for several.</summary>
  public const string Package = "--package";

  /// <summary>Reads only what a plan changes, what a changed line joins to it, and what holds them.</summary>
  public const string DiffsOnly = "--diffs-only";

  /// <summary>A note's Markdown text; not <c>--text</c>, which asks for readable output.</summary>
  public const string Message = "--message";

  /// <summary>Makes a comment an inside comment: inside the box given, or the world view.</summary>
  public const string Inside = "--inside";

  /// <summary>Only threads on this box or line.</summary>
  public const string On = "--on";

  /// <summary>Only threads waiting for an agent: whose last note isn't an agent's.</summary>
  public const string Waiting = "--waiting";

  /// <summary>How many build units to read at the same time, for one generate run.</summary>
  public const string Parallel = "--parallel";

  /// <summary>A region's shape.</summary>
  public const string Shape = "--shape";

  /// <summary>Whether a region has an empty middle.</summary>
  public const string Hollow = "--hollow";

  /// <summary>The hollow region a region goes in the middle of.</summary>
  public const string MiddleOf = "--middle-of";

  /// <summary>Clears how a region is arranged on a level.</summary>
  public const string Reset = "--reset";

  /// <summary>The node whose place in a region is reverted.</summary>
  public const string Node = "--node";

  /// <summary>Whether a region is a fitted part of its parent.</summary>
  public const string SubRegion = "--sub-region";

  /// <summary>How far right a region's center is.</summary>
  public const string X = "--x";

  /// <summary>How far down a region's center is.</summary>
  public const string Y = "--y";

  /// <summary>How far a region is turned.</summary>
  public const string Rotation = "--rotation";

  /// <summary>A region's width.</summary>
  public const string Width = "--width";

  /// <summary>A region's height.</summary>
  public const string Height = "--height";

  /// <summary>The width of a hollow region's middle.</summary>
  public const string MiddleWidth = "--middle-width";

  /// <summary>The height of a hollow region's middle.</summary>
  public const string MiddleHeight = "--middle-height";

  /// <summary>The part of its parent a sub-region takes up.</summary>
  public const string Share = "--share";

  /// <summary>A region's color.</summary>
  public const string Color = "--color";

  /// <summary>The map level a region is made or arranged on.</summary>
  public const string Level = "--level";
}
