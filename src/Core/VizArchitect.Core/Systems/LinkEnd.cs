using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// Names one end of a link: a build unit, by its component's ID and its own ID (unique only within
/// that component), a system or a region, by its ID, or a type or member found in code, by its owner and key.
/// </summary>
public sealed record LinkEnd
{
  private LinkEnd(ItemKind kind, ItemId? componentId, ItemId? id, CodeOwner? codeOwner, CodeKey? codeKey)
  {
    Kind = kind;
    ComponentId = componentId;
    Id = id;
    CodeOwner = codeOwner;
    CodeKey = codeKey;
  }

  /// <summary>
  /// The build unit with this ID in the component with that ID.
  /// </summary>
  public static LinkEnd ForBuildUnit(ItemId componentId, ItemId id) => new LinkEnd(ItemKind.BuildUnit, componentId, id, null, null);

  /// <summary>
  /// The open system, by its ID.
  /// </summary>
  public static LinkEnd ForSystem(ItemId id) => new LinkEnd(ItemKind.System, null, id, null, null);

  /// <summary>
  /// The external system with this ID.
  /// </summary>
  public static LinkEnd ForExternalSystem(ItemId id) => new LinkEnd(ItemKind.ExternalSystem, null, id, null, null);

  /// <summary>
  /// The region with this ID.
  /// </summary>
  public static LinkEnd ForRegion(ItemId id) => new LinkEnd(ItemKind.Region, null, id, null, null);

  /// <summary>
  /// The type or member with this key, held by this build unit or package.
  /// </summary>
  /// <exception cref="ArgumentException">The kind isn't a type or a member.</exception>
  public static LinkEnd ForCode(ItemKind kind, CodeOwner owner, CodeKey key)
  {
    if (kind != ItemKind.Type && kind != ItemKind.Member)
    {
      throw new ArgumentException("A code end is a type or a member.", nameof(kind));
    }

    return new LinkEnd(kind, null, null, owner, key);
  }

  /// <summary>
  /// What kind of item the end is.
  /// </summary>
  public ItemKind Kind { get; }

  /// <summary>
  /// The ID of the component a build unit end is in. Null for any other kind.
  /// </summary>
  public ItemId? ComponentId { get; }

  /// <summary>
  /// The item's own ID. Null for a code end, which is named by <see cref="CodeOwner"/> and
  /// <see cref="CodeKey"/> instead.
  /// </summary>
  public ItemId? Id { get; }

  /// <summary>
  /// The build unit or package holding a code end. Null for any other kind.
  /// </summary>
  public CodeOwner? CodeOwner { get; }

  /// <summary>
  /// A code end's key. Null for any other kind.
  /// </summary>
  public CodeKey? CodeKey { get; }

  /// <summary>
  /// Whether the end is a type or member found in code.
  /// </summary>
  public bool IsCode => CodeKey is not null;
}
