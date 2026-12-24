using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// Names one map level. A package group's home is the level it was last changed on: where it's drawn
/// when it holds no package shown anywhere. A region keeps one arrangement per level. All
/// parts empty means the system's level.
/// </summary>
public sealed record MapLevelKey
{
  private MapLevelKey(bool isWorld, ItemId? componentId, CodeOwner? owner, CodeKey? key)
  {
    IsWorld = isWorld;
    ComponentId = componentId;
    Owner = owner;
    Key = key;
  }

  /// <summary>Whether it's the world level, showing the open system and the external systems.</summary>
  public bool IsWorld { get; }

  /// <summary>The component, for its level; null otherwise.</summary>
  public ItemId? ComponentId { get; }

  /// <summary>The build unit, package, package group or region whose inside the level shows; null for the other levels.</summary>
  public CodeOwner? Owner { get; }

  /// <summary>The code node inside <see cref="Owner"/> the level shows; null for the owner itself.</summary>
  public CodeKey? Key { get; }

  /// <summary>The world level.</summary>
  public static MapLevelKey ForWorld() => new MapLevelKey(true, null, null, null);

  /// <summary>The system's level.</summary>
  public static MapLevelKey ForSystem() => new MapLevelKey(false, null, null, null);

  /// <summary>The level of the component with this ID.</summary>
  public static MapLevelKey ForComponent(ItemId componentId) => new MapLevelKey(false, componentId, null, null);

  /// <summary>The level showing the inside of a build unit, a package, a package group or a region, or a code node in one.</summary>
  public static MapLevelKey ForBox(CodeOwner owner, CodeKey? key) => new MapLevelKey(false, null, owner, key);
}
