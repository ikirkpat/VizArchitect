using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// The files that hold links: each link is saved in its source's file.
/// </summary>
internal static class LinkFiles
{
  /// <summary>
  /// The files of these link sources.
  /// </summary>
  public static IReadOnlyList<ItemRef> Of(IEnumerable<LinkEnd> sources)
  {
    return sources
      .Select(FileOf)
      .ToList();
  }

  /// <summary>
  /// The file of one link source: the system's own file, an external system's, a region's, or a build unit's.
  /// </summary>
  public static ItemRef FileOf(LinkEnd source)
  {
    switch (source.Kind)
    {
      case ItemKind.System:
        return ItemRef.TheSystem;
      case ItemKind.ExternalSystem:
        return ItemRef.ForExternalSystem(source.Id!);
      case ItemKind.Region:
        return ItemRef.ForRegion(source.Id!);
      default:
        return ItemRef.ForBuildUnit(source.ComponentId!, source.Id!);
    }
  }
}
