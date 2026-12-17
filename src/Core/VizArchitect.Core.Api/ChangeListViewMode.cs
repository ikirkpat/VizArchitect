namespace VizArchitect.Core.Api;

/// <summary>
/// How a map window's plan change list lays out its entries.
/// </summary>
public enum ChangeListViewMode
{
  /// <summary>A tree that follows the map, as the plan's change tree comes.</summary>
  Structured,

  /// <summary>
  /// The Structured tree, with each run of single entries below the components folded onto one
  /// line that shows the last entry and the path of the ones above it.
  /// </summary>
  Compact,

  /// <summary>
  /// A flat list, in tree order, of only the entries the plan changes itself, each with its path.
  /// </summary>
  Minimal,
}
