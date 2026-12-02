namespace VizArchitect.Core.Planning;

/// <summary>
/// What a planner does to an item while a plan is open.
/// </summary>
public enum PlanEditKind
{
  /// <summary>Adds the item.</summary>
  Add,

  /// <summary>Changes the item's fields, which can include a new ID.</summary>
  Edit,

  /// <summary>Removes the item.</summary>
  Remove,
}
