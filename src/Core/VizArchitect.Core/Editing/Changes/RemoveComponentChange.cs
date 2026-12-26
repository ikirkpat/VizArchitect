using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Removes a component, its build units and their links. The next save deletes their files and
/// code files, and rewrites the files of build units outside it whose links pointed in, and of regions
/// it was in.
/// </summary>
public sealed class RemoveComponentChange : ISystemChange
{
  private readonly ItemId id;
  private IReadOnlyList<ItemRef> filesToDelete;
  private IReadOnlyList<ItemRef> filesToWrite = Array.Empty<ItemRef>();

  /// <summary>
  /// Creates the change.
  /// </summary>
  public RemoveComponentChange(ItemId id)
  {
    this.id = id;
    filesToDelete = new[] { ItemRef.ForComponent(id) };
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
    IReadOnlyList<BuildUnit> buildUnits = BuildUnitsOf(system, id);
    IReadOnlyList<LinkEnd> outsideSources = system.SourcesLinkingInto(id);
    string name = system.Components.Single(component => component.Id == id).Name;
    List<Region> regionsBefore = system.Regions.ToList();
    system.RemoveComponent(id);
    Summary = ChangeSummary.ForOne(ChangeAction.Removed, ItemKind.Component, name);

    filesToWrite = LinkFiles.Of(outsideSources).Concat(RegionFiles.OfRegionsThatChanged(regionsBefore, system.Regions)).ToList();

    filesToDelete = new[] { ItemRef.ForComponent(id) }
      .Concat(buildUnits.Select(buildUnit => ItemRef.ForBuildUnit(id, buildUnit.Id)))
      .Concat(CodeFileRefs.Of(id, buildUnits))
      .ToList();
  }

  private static IReadOnlyList<BuildUnit> BuildUnitsOf(SoftwareSystem system, ItemId componentId)
  {
    Component? component = system.Components.FirstOrDefault(candidate => candidate.Id == componentId);
    return component?.BuildUnits ?? Array.Empty<BuildUnit>();
  }
}
