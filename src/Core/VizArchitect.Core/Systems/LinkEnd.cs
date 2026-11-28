using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// Names one end of a link: a build unit, by its component's ID and its own ID (unique only within
/// that component), or a system, by its ID.
/// </summary>
public sealed record LinkEnd
{
  private LinkEnd(ItemKind kind, ItemId? componentId, ItemId id)
  {
    Kind = kind;
    ComponentId = componentId;
    Id = id;
  }

  /// <summary>
  /// The build unit with this ID in the component with that ID.
  /// </summary>
  public static LinkEnd ForBuildUnit(ItemId componentId, ItemId id) => new LinkEnd(ItemKind.BuildUnit, componentId, id);

  /// <summary>
  /// The open system, by its ID.
  /// </summary>
  public static LinkEnd ForSystem(ItemId id) => new LinkEnd(ItemKind.System, null, id);

  /// <summary>
  /// The external system with this ID.
  /// </summary>
  public static LinkEnd ForExternalSystem(ItemId id) => new LinkEnd(ItemKind.ExternalSystem, null, id);

  /// <summary>
  /// What kind of item the end is.
  /// </summary>
  public ItemKind Kind { get; }

  /// <summary>
  /// The ID of the component a build unit end is in. Null for any other kind.
  /// </summary>
  public ItemId? ComponentId { get; }

  /// <summary>
  /// The item's own ID.
  /// </summary>
  public ItemId Id { get; }
}
