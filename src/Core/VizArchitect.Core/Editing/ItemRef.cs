using VizArchitect.Core.Systems;

namespace VizArchitect.Core.Editing;

/// <summary>
/// Points at one item that has its own file in the system folder: the system itself, or one
/// component.
/// </summary>
public sealed record ItemRef
{
  private ItemRef(ItemId? componentId)
  {
    ComponentId = componentId;
  }

  /// <summary>
  /// The system itself (its <c>system.json</c>).
  /// </summary>
  public static ItemRef TheSystem { get; } = new ItemRef((ItemId?)null);

  /// <summary>
  /// The component with this ID (its <c>components/&lt;id&gt;.json</c>).
  /// </summary>
  public static ItemRef ForComponent(ItemId componentId) => new ItemRef(componentId);

  /// <summary>
  /// The component's ID, or null when this points at the system.
  /// </summary>
  public ItemId? ComponentId { get; }

  /// <summary>
  /// Whether this points at the system rather than a component.
  /// </summary>
  public bool IsSystem => ComponentId is null;
}
