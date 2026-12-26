using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning;

/// <summary>
/// Names placed nodes and map levels the way another state of the system does, given how it names
/// items: a plan's shown system for the actual state's, or the other way around.
/// </summary>
public static class PlanItemRenames
{
  // A node and a level don't say what kind of code item theirs is, so each kind is tried.
  private static readonly ItemKind[] CodeKinds =
  {
    ItemKind.Type,
    ItemKind.Member,
    ItemKind.Namespace,
    ItemKind.CodeFolder,
    ItemKind.CodeFile,
  };

  /// <summary>
  /// The node under its new name.
  /// </summary>
  public static PlacedNode Node(PlacedNode node, Func<PlanItemRef, PlanItemRef> map)
  {
    if (node.Owner is not CodeOwner owner)
    {
      return node;
    }

    PlanItemRef item = node.Key is null ? map(PlanItemRef.ForOwner(owner)) : Code(owner, node.Key, map);
    return item.ToNode() ?? node;
  }

  /// <summary>
  /// The level under its new name.
  /// </summary>
  public static MapLevelKey Level(MapLevelKey level, Func<PlanItemRef, PlanItemRef> map)
  {
    if (level.ComponentId is not null)
    {
      return MapLevelKey.ForComponent(map(PlanItemRef.ForComponent(level.ComponentId)).Id!);
    }

    if (level.Owner is not CodeOwner owner)
    {
      return level;
    }

    if (level.Key is not null)
    {
      PlanItemRef code = Code(owner, level.Key, map);
      return MapLevelKey.ForBox(code.CodeOwner!, code.CodeKey);
    }

    return MapLevelKey.ForBox(map(PlanItemRef.ForOwner(owner)).ToOwner() ?? owner, null);
  }

  private static PlanItemRef Code(CodeOwner owner, CodeKey key, Func<PlanItemRef, PlanItemRef> map)
  {
    List<PlanItemRef> named = CodeKinds.Select(kind => map(PlanItemRef.ForCode(kind, owner, key))).ToList();
    return named.FirstOrDefault(item => item.CodeKey != key || item.CodeOwner != owner) ?? named[0];
  }
}
