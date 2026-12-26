using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Removes an external system, with the links to and from it. The next save deletes its file and
/// rewrites the files of the systems whose links pointed at it.
/// </summary>
public sealed class RemoveExternalSystemChange : ISystemChange
{
  private readonly ItemId id;
  private IReadOnlyList<ItemRef> filesToWrite = Array.Empty<ItemRef>();

  /// <summary>
  /// Creates the change.
  /// </summary>
  public RemoveExternalSystemChange(ItemId id)
  {
    this.id = id;
    FilesToDelete = new[] { ItemRef.ForExternalSystem(id) };
  }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite => filesToWrite;

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete { get; }

  /// <inheritdoc />
  public ChangeSummary? Summary { get; private set; }

  /// <inheritdoc />
  public void ApplyTo(SoftwareSystem system)
  {
    LinkEnd removed = LinkEnd.ForExternalSystem(id);
    IReadOnlyList<LinkEnd> sources = system.SourcesLinkingTo(removed);
    string name = system.ExternalSystems.Single(external => external.Id == id).Name;
    List<Region> regionsBefore = system.Regions.ToList();
    system.RemoveExternalSystem(id);
    Summary = ChangeSummary.ForOne(ChangeAction.Removed, ItemKind.ExternalSystem, name);

    filesToWrite = LinkFiles.Of(sources).Concat(RegionFiles.OfRegionsThatChanged(regionsBefore, system.Regions)).ToList();
  }
}
