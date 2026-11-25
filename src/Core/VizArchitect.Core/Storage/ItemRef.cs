using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Storage;

/// <summary>
/// Points at one item that has its own file in the system folder: the system itself, one
/// component, or one build unit.
/// </summary>
public sealed record ItemRef
{
  private ItemRef(ItemId? componentId, ItemId? buildUnitId)
  {
    ComponentId = componentId;
    BuildUnitId = buildUnitId;
  }

  /// <summary>
  /// The system itself (its <c>system.json</c>).
  /// </summary>
  public static ItemRef TheSystem { get; } = new ItemRef(null, null);

  /// <summary>
  /// The component with this ID (its <c>components/&lt;id&gt;.json</c>).
  /// </summary>
  public static ItemRef ForComponent(ItemId componentId) => new ItemRef(componentId, null);

  /// <summary>
  /// The build unit with this ID in the component with that ID.
  /// </summary>
  public static ItemRef ForBuildUnit(ItemId componentId, ItemId buildUnitId) => new ItemRef(componentId, buildUnitId);

  /// <summary>
  /// The component's ID, or the build unit's owner component's ID. Null when this points at the
  /// system.
  /// </summary>
  public ItemId? ComponentId { get; }

  /// <summary>
  /// The build unit's ID, or null when this doesn't point at a build unit.
  /// </summary>
  public ItemId? BuildUnitId { get; }

  /// <summary>
  /// Whether this points at the system rather than a component or build unit.
  /// </summary>
  public bool IsSystem => ComponentId is null;

  /// <summary>
  /// Whether this points at a build unit.
  /// </summary>
  public bool IsBuildUnit => BuildUnitId is not null;
}
