using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Removes a build unit from its component, with its links. The next save deletes its file and its
/// code file, and rewrites the files of build units whose links pointed at it. Code links into it
/// from other build units stay, as mismatches.
/// </summary>
public sealed class RemoveBuildUnitChange : ISystemChange
{
  private readonly ItemId componentId;
  private readonly ItemId id;
  private IReadOnlyList<ItemRef> filesToWrite = Array.Empty<ItemRef>();
  private IReadOnlyList<ItemRef> filesToDelete;

  /// <summary>
  /// Creates the change.
  /// </summary>
  public RemoveBuildUnitChange(ItemId componentId, ItemId id)
  {
    this.componentId = componentId;
    this.id = id;
    filesToDelete = new[] { ItemRef.ForBuildUnit(componentId, id) };
  }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite => filesToWrite;

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete => filesToDelete;

  /// <inheritdoc />
  public ChangeSummary? Summary { get; private set; }

  /// <inheritdoc />
  public void ApplyTo(SoftwareSystem system)
  {
    LinkEnd removed = LinkEnd.ForBuildUnit(componentId, id);
    IReadOnlyList<LinkEnd> sources = system.SourcesLinkingTo(removed);
    IReadOnlyList<BuildUnit> removedBuildUnit = system.Components
      .Where(component => component.Id == componentId)
      .SelectMany(component => component.BuildUnits)
      .Where(buildUnit => buildUnit.Id == id)
      .ToList();

    string name = removedBuildUnit.Single().Name;
    List<Region> regionsBefore = system.Regions.ToList();
    system.RemoveBuildUnit(componentId, id);
    Summary = ChangeSummary.ForOne(ChangeAction.Removed, ItemKind.BuildUnit, name);

    filesToWrite = LinkFiles.Of(sources).Concat(RegionFiles.OfRegionsThatChanged(regionsBefore, system.Regions)).ToList();
    filesToDelete = filesToDelete.Concat(CodeFileRefs.Of(componentId, removedBuildUnit)).ToList();
  }
}
