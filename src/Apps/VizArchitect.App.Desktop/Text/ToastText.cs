namespace VizArchitect.App.Desktop.Text;

/// <summary>
/// Text of the toasts that confirm a change: one format per kind of change. <c>{0}</c> is what
/// changed (one item's name, or a count of items) and <c>{1}</c>, where a format has it, is what
/// it was renamed to, linked to, or put into or taken out of.
/// </summary>
public static class ToastText
{
  /// <summary>An item was added.</summary>
  public const string AddedFormat = "{0} added";

  /// <summary>An item's details were edited.</summary>
  public const string EditedFormat = "{0} edited";

  /// <summary>An item was given a new name.</summary>
  public const string RenamedFormat = "{0} renamed to {1}";

  /// <summary>An item was removed.</summary>
  public const string RemovedFormat = "{0} removed";

  /// <summary>An item was moved.</summary>
  public const string MovedFormat = "{0} moved";

  /// <summary>An item was linked to another.</summary>
  public const string LinkedFormat = "{0} linked to {1}";

  /// <summary>A link between two items was removed.</summary>
  public const string UnlinkedFormat = "Link from {0} to {1} removed";

  /// <summary>Packages were put into a new group.</summary>
  public const string GroupedFormat = "{0} grouped as {1}";

  /// <summary>A group was taken away, leaving its packages.</summary>
  public const string UngroupedFormat = "Group {0} ungrouped";

  /// <summary>Packages joined a group.</summary>
  public const string JoinedGroupFormat = "{0} added to group {1}";

  /// <summary>Packages left their group.</summary>
  public const string LeftGroupFormat = "{0} removed from group {1}";

  /// <summary>Items were put in a region.</summary>
  public const string PlacedInRegionFormat = "{0} moved into region {1}";

  /// <summary>Items were taken out of their regions.</summary>
  public const string TakenOutOfRegionFormat = "{0} removed from its region";

  /// <summary>A region was put in a hollow region's middle.</summary>
  public const string PutInMiddleFormat = "{0} moved into the middle of {1}";

  /// <summary>A region was taken out of a hollow region's middle.</summary>
  public const string TakenOutOfMiddleFormat = "{0} moved out of the middle of {1}";

  /// <summary>A nested region was fitted to the region around it.</summary>
  public const string MadeSubRegionFormat = "{0} made a sub-region";

  /// <summary>A sub-region was given a new place among the others.</summary>
  public const string ReorderedFormat = "{0} moved to a new place in its region";

  /// <summary>A region was divided equally between its sub-regions.</summary>
  public const string SharedEquallyFormat = "{0} shared equally";

  /// <summary>Regions were moved, resized or turned.</summary>
  public const string ArrangedFormat = "{0} arranged";

  /// <summary>A level's regions went back to where the map's layout puts them.</summary>
  public const string LayoutResetFormat = "Layout of {0} reset";

  /// <summary>A planned change was taken back out of the plan.</summary>
  public const string RevertedFormat = "Change to {0} reverted";

  /// <summary>Code was generated.</summary>
  public const string GeneratedFormat = "Code generated for {0}";

  /// <summary>All code was refreshed.</summary>
  public const string RefreshedFormat = "Code refreshed for {0}";

  /// <summary>A plan was started.</summary>
  public const string PlanStartedFormat = "Plan {0} started";

  /// <summary>A plan's details were edited.</summary>
  public const string PlanEditedFormat = "Plan {0} edited";

  /// <summary>A plan was deleted.</summary>
  public const string PlanDeletedFormat = "Plan {0} deleted";

  /// <summary>The shared code location was set.</summary>
  public const string CodeLocationSetFormat = "Code location of {0} set";

  /// <summary>The system was saved.</summary>
  public const string SavedFormat = "{0} saved";

  /// <summary>What changed, when it's several items.</summary>
  public const string ItemCountFormat = "{0} items";

  /// <summary>Added to the end of a toast for a change made in a plan.</summary>
  public const string InPlanFormat = "{0} in plan {1}";

  /// <summary>Shown when another app saved the system and it was read again.</summary>
  public const string Reloaded = "Reloaded: another app saved this system";
}
