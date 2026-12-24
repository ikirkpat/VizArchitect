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

  /// <summary>The open system was saved.</summary>
  Saved,

  /// <summary>Items were put in a region.</summary>
  PlacedInRegion,

  /// <summary>Items were taken out of their regions.</summary>
  TakenOutOfRegion,

  /// <summary>A region was put in a hollow region's middle.</summary>
  PutInMiddle,

  /// <summary>A region was taken out of a hollow region's middle.</summary>
  TakenOutOfMiddle,

  /// <summary>A nested region was fitted to the region around it.</summary>
  MadeSubRegion,

  /// <summary>A sub-region was given a new place among the others.</summary>
  Reordered,

  /// <summary>A region was divided equally between its sub-regions.</summary>
  SharedEqually,

  /// <summary>Regions were moved, resized or turned on a level.</summary>
  Arranged,

  /// <summary>A level's regions went back to where the automatic layout puts them.</summary>
  LayoutReset,
}
