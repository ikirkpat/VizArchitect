using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// Finds the items reached from some starting boxes by following branches of links, for Expand
/// Diffs From Here. A branch goes one way only, like a call stack: down (a link's source to its
/// target: what an item calls, inherits from or implements) or up (target to source), through any
/// number of items, and never turns around. Code links go node to node; links between build units
/// (saved links and source references) go build unit to build unit. A branch is kept only up to
/// its last diff item, so an item counts only when a diff item is at or past it on its branch.
/// Reaching a node doesn't reach the box around it, and reaching a build unit doesn't reach its code.
/// </summary>
public static class ConnectionTrace
{
  private enum Way
  {
    Down,
    Up,
  }

  /// <summary>
  /// The items reached from the starting boxes: each box's own item and every node inside it in
  /// the grouping (a build unit's box: the build unit and all its code), which always count, then
  /// every item on a branch from them, down or up, up to the branch's last diff item.
  /// </summary>
  /// <param name="shown">The system shown, whose links between build units are followed.</param>
  /// <param name="index">The shown system's code, indexed, whose code links are followed.</param>
  /// <param name="starting">The boxes to start from.</param>
  /// <param name="grouping">The grouping that decides which nodes are inside a starting box.</param>
  /// <param name="isDiff">Whether a node or build unit is a diff item.</param>
  public static ReachedItems From(
    SoftwareSystem shown,
    CodeIndex index,
    IReadOnlyCollection<CodeBoxKey> starting,
    CodeGrouping grouping,
    Func<CodeBoxKey, bool> isDiff)
  {
    BuildUnitLinks buildUnitLinks = BuildUnitLinksOf(shown);
    List<CodeBoxKey> startItems = starting.SelectMany(box => StartItemsOf(index, box, grouping)).ToList();

    HashSet<CodeBoxKey> reached = new HashSet<CodeBoxKey>(startItems);
    reached.UnionWith(BranchItems(index, buildUnitLinks, startItems, Way.Down, isDiff));
    reached.UnionWith(BranchItems(index, buildUnitLinks, startItems, Way.Up, isDiff));

    return new ReachedItems(shown, index, grouping, reached);
  }

  // The items on branches from the start items going one way, each branch cut after its last diff
  // item: walk that way, then walk back from the diff items found, only through walked items.
  private static HashSet<CodeBoxKey> BranchItems(
    CodeIndex index,
    BuildUnitLinks buildUnitLinks,
    IReadOnlyCollection<CodeBoxKey> startItems,
    Way way,
    Func<CodeBoxKey, bool> isDiff)
  {
    Way back = Opposite(way);
    HashSet<CodeBoxKey> walked = Walk(startItems, item => NextItemsOf(index, buildUnitLinks, item, way), _ => true);
    List<CodeBoxKey> diffs = walked.Where(isDiff).ToList();

    return Walk(diffs, item => NextItemsOf(index, buildUnitLinks, item, back), walked.Contains);
  }

  // Every item reached from the first ones by taking steps, breadth first, each item once,
  // stepping only onto items that are allowed.
  private static HashSet<CodeBoxKey> Walk(
    IEnumerable<CodeBoxKey> first,
    Func<CodeBoxKey, IEnumerable<CodeBoxKey>> stepsFrom,
    Func<CodeBoxKey, bool> isAllowed)
  {
    HashSet<CodeBoxKey> visited = new HashSet<CodeBoxKey>(first);
    Queue<CodeBoxKey> toVisit = new Queue<CodeBoxKey>(visited);
    while (toVisit.Count > 0)
    {
      CodeBoxKey item = toVisit.Dequeue();
      foreach (CodeBoxKey next in stepsFrom(item))
      {
        if (isAllowed(next) && visited.Add(next))
        {
          toVisit.Enqueue(next);
        }
      }
    }

    return visited;
  }

  private static Way Opposite(Way way)
  {
    if (way == Way.Down)
    {
      return Way.Up;
    }

    return Way.Down;
  }

  // A box's own item and every node inside it in the grouping. Only a build unit's or a node's
  // box starts anything: the boxes Expand Diffs From Here takes.
  private static IEnumerable<CodeBoxKey> StartItemsOf(CodeIndex index, CodeBoxKey box, CodeGrouping grouping)
  {
    bool isNode = box.Key is not null;
    if (!isNode && !box.Owner.IsBuildUnit)
    {
      return Array.Empty<CodeBoxKey>();
    }

    return NodesInside(index, box, grouping).Prepend(box);
  }

  private static IEnumerable<CodeBoxKey> NodesInside(CodeIndex index, CodeBoxKey box, CodeGrouping grouping)
  {
    foreach (CodeNode child in index.ChildrenOf(box.Owner, box.Key, grouping))
    {
      CodeBoxKey childKey = new CodeBoxKey(box.Owner, child.Key);
      yield return childKey;
      foreach (CodeBoxKey inside in NodesInside(index, childKey, grouping))
      {
        yield return inside;
      }
    }
  }

  // One step one way: a node to the far node of each code link with it at the near end; a build
  // unit to the far build unit of each link between build units with it at the near end.
  private static IEnumerable<CodeBoxKey> NextItemsOf(
    CodeIndex index,
    BuildUnitLinks buildUnitLinks,
    CodeBoxKey item,
    Way way)
  {
    if (item.Key is not null)
    {
      return NextNodesOf(index, item, way);
    }

    if (way == Way.Down)
    {
      return buildUnitLinks.Down[item];
    }

    return buildUnitLinks.Up[item];
  }

  private static IEnumerable<CodeBoxKey> NextNodesOf(CodeIndex index, CodeBoxKey node, Way way)
  {
    Way back = Opposite(way);
    foreach (Integration link in index.LinksAt(node))
    {
      LinkEnd near = NearEndOf(link, way);
      LinkEnd far = NearEndOf(link, back);
      CodeBoxKey? farNode = NodeAt(far);
      if (NodeAt(near) == node && farNode is not null)
      {
        yield return farNode;
      }
    }
  }

  // The end a step starts from: going down, the link's source; going up, its target.
  private static LinkEnd NearEndOf(Integration link, Way way)
  {
    if (way == Way.Down)
    {
      return link.Source;
    }

    return link.Target;
  }

  private static CodeBoxKey? NodeAt(LinkEnd end)
  {
    if (end.CodeOwner is null || end.CodeKey is null)
    {
      return null;
    }

    return new CodeBoxKey(end.CodeOwner, end.CodeKey);
  }

  // Each build unit's box, with the build units' boxes its links between build units reach going
  // down (source to target) and going up (target to source).
  private static BuildUnitLinks BuildUnitLinksOf(SoftwareSystem shown)
  {
    List<(CodeBoxKey Source, CodeBoxKey Target)> links = shown.AllLinks()
      .Where(link => IsBuildUnit(link.Source) && IsBuildUnit(link.Target))
      .Select(link => (Source: BuildUnitBoxOf(link.Source), Target: BuildUnitBoxOf(link.Target)))
      .ToList();

    ILookup<CodeBoxKey, CodeBoxKey> down = links.ToLookup(link => link.Source, link => link.Target);
    ILookup<CodeBoxKey, CodeBoxKey> up = links.ToLookup(link => link.Target, link => link.Source);
    return new BuildUnitLinks(down, up);
  }

  private static bool IsBuildUnit(LinkEnd end) => end.Kind == ItemKind.BuildUnit && !end.IsCode;

  private static CodeBoxKey BuildUnitBoxOf(LinkEnd end)
  {
    CodeOwner owner = CodeOwner.ForBuildUnit(end.ComponentId!, end.Id!);
    return new CodeBoxKey(owner, null);
  }

  private sealed record BuildUnitLinks(ILookup<CodeBoxKey, CodeBoxKey> Down, ILookup<CodeBoxKey, CodeBoxKey> Up);
}
