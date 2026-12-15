using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// Finds the items reached from some starting boxes by following links, for Expand Diffs From
/// Here. Code links (calls, inherits, implements) go node to node, both ways; links between build
/// units (saved links and source references) go build unit to build unit, both ways. Reaching a
/// node doesn't reach the box around it, and reaching a build unit doesn't reach its code.
/// </summary>
public static class ConnectionTrace
{
  /// <summary>
  /// The items reached from the starting boxes: each box's own item and every node inside it in
  /// the grouping (a build unit's box: the build unit and all its code), then whatever their
  /// links reach, breadth first, as far as the links go.
  /// </summary>
  public static ReachedItems From(
    SoftwareSystem shown,
    CodeIndex index,
    IReadOnlyCollection<CodeBoxKey> starting,
    CodeGrouping grouping)
  {
    ILookup<CodeBoxKey, CodeBoxKey> buildUnitLinks = BuildUnitLinksOf(shown);
    HashSet<CodeBoxKey> reached = new HashSet<CodeBoxKey>();
    Queue<CodeBoxKey> toVisit = new Queue<CodeBoxKey>();
    foreach (CodeBoxKey item in starting.SelectMany(box => StartItemsOf(index, box, grouping)))
    {
      Visit(item, reached, toVisit);
    }

    while (toVisit.Count > 0)
    {
      CodeBoxKey item = toVisit.Dequeue();
      foreach (CodeBoxKey next in NextItemsOf(index, buildUnitLinks, item))
      {
        Visit(next, reached, toVisit);
      }
    }

    return new ReachedItems(shown, index, grouping, reached);
  }

  private static void Visit(CodeBoxKey item, HashSet<CodeBoxKey> reached, Queue<CodeBoxKey> toVisit)
  {
    if (reached.Add(item))
    {
      toVisit.Enqueue(item);
    }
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

  // A node reaches the far node of each code link at it; a build unit the far build unit of each
  // link between build units.
  private static IEnumerable<CodeBoxKey> NextItemsOf(
    CodeIndex index,
    ILookup<CodeBoxKey, CodeBoxKey> buildUnitLinks,
    CodeBoxKey item)
  {
    if (item.Key is null)
    {
      return buildUnitLinks[item];
    }

    return index.LinksAt(item).Select(link => FarNodeOf(link, item)).OfType<CodeBoxKey>();
  }

  private static CodeBoxKey? FarNodeOf(Integration link, CodeBoxKey near)
  {
    CodeBoxKey? source = NodeAt(link.Source);
    CodeBoxKey? target = NodeAt(link.Target);
    return source == near ? target : source;
  }

  private static CodeBoxKey? NodeAt(LinkEnd end)
  {
    if (end.CodeOwner is null || end.CodeKey is null)
    {
      return null;
    }

    return new CodeBoxKey(end.CodeOwner, end.CodeKey);
  }

  // Each build unit's box, with the build units' boxes its links between build units join, both ways.
  private static ILookup<CodeBoxKey, CodeBoxKey> BuildUnitLinksOf(SoftwareSystem shown)
  {
    return shown.AllLinks()
      .Where(link => IsBuildUnit(link.Source) && IsBuildUnit(link.Target))
      .SelectMany(link => new[]
      {
        (From: BuildUnitBoxOf(link.Source), To: BuildUnitBoxOf(link.Target)),
        (From: BuildUnitBoxOf(link.Target), To: BuildUnitBoxOf(link.Source)),
      })
      .ToLookup(pair => pair.From, pair => pair.To);
  }

  private static bool IsBuildUnit(LinkEnd end) => end.Kind == ItemKind.BuildUnit && !end.IsCode;

  private static CodeBoxKey BuildUnitBoxOf(LinkEnd end)
  {
    CodeOwner owner = CodeOwner.ForBuildUnit(end.ComponentId!, end.Id!);
    return new CodeBoxKey(owner, null);
  }
}
