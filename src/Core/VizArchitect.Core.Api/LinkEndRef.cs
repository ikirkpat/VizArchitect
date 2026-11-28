using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// Names one end of a link: a build unit, by its component's ID and its own ID, or a system, by its
/// ID.
/// </summary>
/// <param name="Kind">What kind of item the end is.</param>
/// <param name="ComponentId">The ID of the component a build unit end is in; null for any other kind.</param>
/// <param name="Id">The item's own ID.</param>
public readonly record struct LinkEndRef(ItemKind Kind, ItemId? ComponentId, ItemId Id)
{
  /// <summary>
  /// The build unit with this ID in the component with that ID.
  /// </summary>
  public static LinkEndRef ForBuildUnit(ItemId componentId, ItemId id) => new LinkEndRef(ItemKind.BuildUnit, componentId, id);

  /// <summary>
  /// The open system, by its ID.
  /// </summary>
  public static LinkEndRef ForSystem(ItemId id) => new LinkEndRef(ItemKind.System, null, id);

  /// <summary>
  /// The external system with this ID.
  /// </summary>
  public static LinkEndRef ForExternalSystem(ItemId id) => new LinkEndRef(ItemKind.ExternalSystem, null, id);
}
