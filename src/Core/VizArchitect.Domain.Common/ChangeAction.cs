namespace VizArchitect.Domain.Common;

/// <summary>
/// What a change to the open system did, used to word the message that confirms it.
/// </summary>
public enum ChangeAction
{
  /// <summary>An item was added.</summary>
  Added,

  /// <summary>An item's details were edited.</summary>
  Edited,

  /// <summary>An item was given a new name.</summary>
  Renamed,

  /// <summary>An item was removed.</summary>
  Removed,

  /// <summary>An item was moved to a new place.</summary>
  Moved,

  /// <summary>Two items were linked.</summary>
  Linked,

  /// <summary>A link between two items was removed.</summary>
  Unlinked,

  /// <summary>External packages were put into a new package group.</summary>
  Grouped,

  /// <summary>A package group was removed, leaving its packages in place.</summary>
  Ungrouped,

  /// <summary>An external package joined a package group.</summary>
  JoinedGroup,

  /// <summary>An external package left its package group.</summary>
  LeftGroup,

  /// <summary>A planned change was taken back out of the plan.</summary>
  Reverted,

  /// <summary>Code was generated for an item.</summary>
  Generated,

  /// <summary>Items were refreshed from the code.</summary>
  Refreshed,

  /// <summary>A plan was started.</summary>
  PlanStarted,

  /// <summary>A plan's details were edited.</summary>
  PlanEdited,

  /// <summary>A plan was deleted.</summary>
  PlanDeleted,

  /// <summary>An item's code location was set.</summary>
  CodeLocationSet,

  /// <summary>How an item's code is grouped on the map was set.</summary>
  GroupingSet,

  /// <summary>The open system was saved.</summary>
  Saved,
}
