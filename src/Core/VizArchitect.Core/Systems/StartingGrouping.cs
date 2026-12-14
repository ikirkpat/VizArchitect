using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// How a system's code is grouped when a map of it first opens: its languages' own way when they
/// all agree, and by namespace otherwise.
/// </summary>
public static class StartingGrouping
{
  /// <summary>
  /// The grouping every build unit's language shares, or by namespace when they differ or there
  /// are no build units.
  /// </summary>
  public static CodeGrouping Of(SoftwareSystem system, NaturalGroupings naturalGroupings)
  {
    List<CodeGrouping> groupings = system.Components
      .SelectMany(component => component.BuildUnits)
      .Select(naturalGroupings.Of)
      .Distinct()
      .ToList();

    if (groupings.Count == 1)
    {
      return groupings[0];
    }

    return CodeGrouping.Namespace;
  }
}
