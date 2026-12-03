using Avalonia;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Works out what a drag of boxes means for package groups when it's released: packages dropped
/// on a group's box join that group, packages dropped outside the group they're in leave it, and
/// anything else (a drag that isn't only packages, or one that changes no group) just moves boxes.
/// </summary>
public static class PackageDrop
{
  /// <summary>
  /// The group the dragged packages go to, or null when the drag changes no group.
  /// </summary>
  /// <param name="dragged">The boxes dragged.</param>
  /// <param name="releasePoint">Where the pointer was released, in map units.</param>
  /// <param name="placements">Where every box sits.</param>
  /// <param name="boxes">Every box on the level, to find the group each package is shown in.</param>
  public static PackageDropTarget? TargetOf(
    IReadOnlyList<MapBoxViewModel> dragged,
    Point releasePoint,
    BoxPlacements placements,
    IReadOnlyList<MapBoxViewModel> boxes)
  {
    if (dragged.Count == 0 || dragged.Any(box => box.PackageName is null))
    {
      return null;
    }

    List<MapBoxViewModel> groups = boxes
      .SelectMany(box => box.WithDescendants())
      .Where(box => box.IsPackageGroup)
      .ToList();
    HashSet<string?> currentGroups = dragged.Select(box => GroupHolding(box, groups)).ToHashSet();

    if (GroupUnder(releasePoint, groups, placements) is string targetKey)
    {
      bool allInItAlready = currentGroups.Count == 1 && currentGroups.Contains(targetKey);
      return allInItAlready ? null : new PackageDropTarget(targetKey);
    }

    bool anyInAGroup = currentGroups.Any(key => key is not null);
    return anyInAGroup ? new PackageDropTarget(null) : null;
  }

  // The smallest group box under the point: a group shown inside another is under it too.
  private static string? GroupUnder(Point point, List<MapBoxViewModel> groups, BoxPlacements placements)
  {
    return groups
      .Where(group => placements.All.TryGetValue(group.Key, out Rect spot) && spot.Contains(point))
      .OrderBy(group => placements.All[group.Key].Width * placements.All[group.Key].Height)
      .Select(group => group.Key)
      .FirstOrDefault();
  }

  // The key of the group box a package is shown inside, or null when it's in none.
  private static string? GroupHolding(MapBoxViewModel package, List<MapBoxViewModel> groups)
  {
    return groups
      .FirstOrDefault(group => group.Children.Any(child => child.Key == package.Key))
      ?.Key;
  }
}
