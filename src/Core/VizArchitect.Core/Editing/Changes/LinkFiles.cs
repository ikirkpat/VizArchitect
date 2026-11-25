using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// The files that hold links: each link is saved in its source build unit's file.
/// </summary>
internal static class LinkFiles
{
  /// <summary>
  /// The files of these source build units.
  /// </summary>
  public static IReadOnlyList<ItemRef> Of(IEnumerable<BuildUnitRef> sources)
  {
    return sources
      .Select(source => ItemRef.ForBuildUnit(source.ComponentId, source.BuildUnitId))
      .ToList();
  }
}
