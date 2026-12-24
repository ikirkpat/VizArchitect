using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// Names one end of a link: a build unit, by its component's ID and its own ID, a system or a
/// region, by its ID, or a type or member found in code, by its owner and key.
/// </summary>
/// <param name="Kind">What kind of item the end is.</param>
/// <param name="ComponentId">The ID of the component a build unit end is in; null for any other kind.</param>
/// <param name="Id">The item's own ID; null for a code end.</param>
/// <param name="CodeOwner">The build unit or package holding a code end; null for any other kind.</param>
/// <param name="CodeKey">A code end's key; null for any other kind.</param>
public readonly record struct LinkEndRef(
  ItemKind Kind,
  ItemId? ComponentId,
  ItemId? Id,
  CodeOwnerRef? CodeOwner,
  CodeKey? CodeKey)
{
  /// <summary>
  /// The build unit with this ID in the component with that ID.
  /// </summary>
  public static LinkEndRef ForBuildUnit(ItemId componentId, ItemId id) => new LinkEndRef(ItemKind.BuildUnit, componentId, id, null, null);

  /// <summary>
  /// The open system, by its ID.
  /// </summary>
  public static LinkEndRef ForSystem(ItemId id) => new LinkEndRef(ItemKind.System, null, id, null, null);

  /// <summary>
  /// The external system with this ID.
  /// </summary>
  public static LinkEndRef ForExternalSystem(ItemId id) => new LinkEndRef(ItemKind.ExternalSystem, null, id, null, null);

  /// <summary>
  /// The region with this ID.
  /// </summary>
  public static LinkEndRef ForRegion(ItemId id) => new LinkEndRef(ItemKind.Region, null, id, null, null);

  /// <summary>
  /// The type or member with this key, held by this build unit or package.
  /// </summary>
  public static LinkEndRef ForCode(ItemKind kind, CodeOwnerRef owner, CodeKey key) => new LinkEndRef(kind, null, null, owner, key);
}
