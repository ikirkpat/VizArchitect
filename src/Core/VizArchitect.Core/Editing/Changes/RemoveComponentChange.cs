using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Removes a component and its build units. The next save deletes their files.
/// </summary>
public sealed class RemoveComponentChange : ISystemChange
{
  private readonly ItemId id;
  private IReadOnlyList<ItemRef> filesToDelete;

  /// <summary>
  /// Creates the change.
  /// </summary>
  public RemoveComponentChange(ItemId id)
  {
    this.id = id;
    filesToDelete = new[] { ItemRef.ForComponent(id) };
  }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite { get; } = Array.Empty<ItemRef>();

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete => filesToDelete;

  /// <inheritdoc />
  public void ApplyTo(SoftwareSystem system)
  {
    IReadOnlyList<BuildUnit> buildUnits = BuildUnitsOf(system, id);
    system.RemoveComponent(id);

    filesToDelete = new[] { ItemRef.ForComponent(id) }
      .Concat(buildUnits.Select(buildUnit => ItemRef.ForBuildUnit(id, buildUnit.Id)))
      .ToList();
  }

  private static IReadOnlyList<BuildUnit> BuildUnitsOf(SoftwareSystem system, ItemId componentId)
  {
    Component? component = system.Components.FirstOrDefault(candidate => candidate.Id == componentId);
    return component?.BuildUnits ?? Array.Empty<BuildUnit>();
  }
}
