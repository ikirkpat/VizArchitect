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

  /// <summary>The kind of item to add.</summary>
  public const string Kind = "--kind";

  /// <summary>The item to put a new or moved item in.</summary>
  public const string Parent = "--parent";

  /// <summary>The code item a flow step uses.</summary>
  public const string Uses = "--uses";

  /// <summary>A flow step's condition or keyword; not <c>--text</c>, which asks for readable output.</summary>
  public const string StepText = "--step-text";

  /// <summary>Which branch of the parent step a flow step goes in.</summary>
  public const string Branch = "--branch";

  /// <summary>The flow step a step goes right after.</summary>
  public const string After = "--after";

  /// <summary>An item's description.</summary>
  public const string Description = "--description";

  /// <summary>An integration point a link starts at.</summary>
  public const string SourcePoint = "--source-point";

  /// <summary>An integration point a link ends at.</summary>
  public const string TargetPoint = "--target-point";

  /// <summary>An integration pattern.</summary>
  public const string Pattern = "--pattern";

  /// <summary>Starts a plan with this ID, and opens it.</summary>
  public const string StartPlan = "--start-plan";

  /// <summary>A new ID for the plan.</summary>
  public const string PlanNewId = "--plan-new-id";

  /// <summary>The plan's title.</summary>
  public const string PlanTitle = "--plan-title";

  /// <summary>The plan's description.</summary>
  public const string PlanDescription = "--plan-description";

  /// <summary>A link of the plan's; repeated for several.</summary>
  public const string PlanLink = "--plan-link";

  /// <summary>Deletes the plan.</summary>
  public const string DeletePlan = "--delete-plan";

  /// <summary>An external package's name; repeated for several.</summary>
  public const string Package = "--package";

  /// <summary>Reads only what a plan changes, what a changed line joins to it, and what holds them.</summary>
  public const string DiffsOnly = "--diffs-only";
}
