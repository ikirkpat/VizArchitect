namespace VizArchitect.Core.Planning;

/// <summary>
/// What a plan entry does to its item.
/// </summary>
public enum PlanEntryChange
{
  /// <summary>The plan adds the item.</summary>
  Added,

  /// <summary>The plan removes the item.</summary>
  Removed,

  /// <summary>The plan changes some of the item's fields.</summary>
  Changed,
}
