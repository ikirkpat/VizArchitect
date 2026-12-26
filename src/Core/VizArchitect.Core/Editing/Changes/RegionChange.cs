using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// A change to regions. The next save writes the file of every region it added or changed, and of
/// those whose connections it changed, since a connection is kept with the region it starts at. It
/// deletes the file of every region that's gone or has a new ID.
/// </summary>
public abstract class RegionChange : ISystemChange
{
  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite { get; private set; } = Array.Empty<ItemRef>();

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete { get; private set; } = Array.Empty<ItemRef>();

  /// <inheritdoc />
  public ChangeSummary? Summary { get; private set; }

  /// <inheritdoc />
  public void ApplyTo(SoftwareSystem system)
  {
    List<Region> before = system.Regions.ToList();
    List<PackageGroup> groupsBefore = system.PackageGroups.ToList();
    List<Integration> linksBefore = system.Integrations.ToList();

    Summary = Change(system);

    HashSet<ItemId> idsBefore = before.Select(region => region.Id).ToHashSet();
    HashSet<ItemId> idsAfter = system.Regions.Select(region => region.Id).ToHashSet();
    FilesToDelete = before.Where(region => !idsAfter.Contains(region.Id)).Select(region => ItemRef.ForRegion(region.Id)).ToList();

    IEnumerable<ItemRef> added = system.Regions.Where(region => !idsBefore.Contains(region.Id)).Select(region => ItemRef.ForRegion(region.Id));
    IEnumerable<ItemRef> changed = RegionFiles.OfRegionsThatChanged(before, system.Regions);
    IEnumerable<ItemRef> groups = PackageGroupFiles.OfGroupsThatChanged(groupsBefore, system.PackageGroups);
    IEnumerable<ItemRef> relinked = LinkFiles.Of(linksBefore.Except(system.Integrations).Select(link => link.Source));
    FilesToWrite = added.Concat(changed).Concat(relinked).Concat(groups).Except(FilesToDelete).ToList();
  }

  /// <summary>
  /// Makes the change, and says what it did.
  /// </summary>
  /// <exception cref="DomainRuleException">The change would break a rule; nothing was changed.</exception>
  protected abstract ChangeSummary Change(SoftwareSystem system);

  /// <summary>
  /// The name of a region in the system.
  /// </summary>
  protected static string NameOf(ItemId id, SoftwareSystem system)
  {
    return system.Regions.FirstOrDefault(region => region.Id == id)?.Name ?? id.Value;
  }
}
