namespace VizArchitect.Domain.Common;

/// <summary>
/// What a plan does to an item, compared with the actual state. An item can have more than one (a
/// renamed and moved class has both), except <see cref="New"/>, <see cref="Removed"/> and
/// <see cref="Unchanged"/>, which stand alone.
/// </summary>
public enum PlanStatus
{
  /// <summary>The plan adds it, or it's inside an item the plan adds.</summary>
  New,

  /// <summary>The plan removes it, or it's inside an item the plan removes.</summary>
  Removed,

  /// <summary>The plan changes a field other than its ID, name or parent, or something inside it.</summary>
  Modified,

  /// <summary>The plan changes its ID or name.</summary>
  Renamed,

  /// <summary>The plan gives it another parent.</summary>
  Moved,

  /// <summary>The plan doesn't touch it or anything inside it.</summary>
  Unchanged,
}
