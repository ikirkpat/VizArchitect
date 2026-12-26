using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// What a code level shows the inside of: the world (the open system and its external systems), the whole system (its components), a component, or a
/// box (a build unit, a package or a node).
/// </summary>
public sealed record CodeScope
{
  private CodeScope(ItemId? componentId, CodeBoxKey? box, bool isWorld = false)
  {
    ComponentId = componentId;
    Box = box;
    IsWorld = isWorld;
  }

  /// <summary>The component, for its level; null otherwise.</summary>
  public ItemId? ComponentId { get; }

  /// <summary>The build unit, package or node; null for a component or the system.</summary>
  public CodeBoxKey? Box { get; }

  /// <summary>Whether it's the world level.</summary>
  public bool IsWorld { get; }

  /// <summary>The world level, showing the open system and its external systems.</summary>
  public static CodeScope ForWorld() => new CodeScope(null, null, true);

  /// <summary>The map level, as regions and package groups name it.</summary>
  public MapLevelKey Level
  {
    get
    {
      if (IsWorld)
      {
        return MapLevelKey.ForWorld();
      }

      if (ComponentId is not null)
      {
        return MapLevelKey.ForComponent(ComponentId);
      }

      return Box is null ? MapLevelKey.ForSystem() : MapLevelKey.ForBox(Box.Owner, Box.Key);
    }
  }

  /// <summary>The system's level, showing its components.</summary>
  public static CodeScope ForSystem() => new CodeScope(null, null);

  /// <summary>The level of the component with this ID.</summary>
  public static CodeScope ForComponent(ItemId componentId) => new CodeScope(componentId, null);

  /// <summary>The level showing the inside of this box.</summary>
  public static CodeScope ForBox(CodeBoxKey box) => new CodeScope(null, box);
}
