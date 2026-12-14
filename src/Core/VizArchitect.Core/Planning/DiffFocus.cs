using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Flows;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning;

/// <summary>
/// Works out which boxes Diffs Only keeps on one level of the map under the open plan: the diff
/// boxes (any plan status but unchanged, or a flagged change), every box a line the plan changes
/// joins to a diff box (either way, one step out), and every box holding one of those. A line the
/// plan leaves unchanged keeps nothing. With Primarily Nodes, the primary set keeps the unchanged
/// source of a changed line into a diff box, but not the unchanged target of one from it.
/// </summary>
public static class DiffFocus
{
  /// <summary>
  /// Which boxes of a code level Diffs Only hides.
  /// </summary>
  /// <param name="map">The level as built under the open plan, with each box's plan status.</param>
  public static DiffFocusResult<CodeBoxKey> ForCodeMap(CodeMap map)
  {
    List<CodeMapBox> boxes = AllBoxes(map.Boxes).ToList();
    HashSet<CodeBoxKey> diffs = boxes.Where(box => IsDiff(box.PlanStatus)).Select(box => box.Key).ToHashSet();
    Dictionary<CodeBoxKey, CodeBoxKey> holders = HoldersOf(map.Boxes);
    List<(CodeBoxKey From, CodeBoxKey To)> lines = map.Lines.Select(line => (line.From, line.To)).ToList();
    List<(CodeBoxKey From, CodeBoxKey To)> changedLines = map.Lines
      .Where(line => IsDiff(line.PlanStatus))
      .Select(line => (line.From, line.To))
      .ToList();

    List<CodeBoxKey> keys = boxes.Select(box => box.Key).ToList();
    return Focus(keys, diffs, holders, lines, changedLines);
  }

  /// <summary>
  /// Which nodes of a method flow Diffs Only hides. A node is joined to its parent, its children
  /// and, for an arrow back, the node it points to; a node's ancestors hold it. The plan doesn't
  /// change those joins, so only the changed nodes and the nodes holding them stay.
  /// </summary>
  /// <param name="tree">The flow as built.</param>
  /// <param name="statusOf">Each node's plan status under the open plan.</param>
  public static DiffFocusResult<string> ForFlow(MethodFlowTree tree, Func<FlowTreeNode, PlanStatusSet?> statusOf)
  {
    List<FlowTreeNode> nodes = AllNodes(tree.Root).ToList();
    HashSet<string> diffs = nodes.Where(node => IsDiff(statusOf(node))).Select(node => node.Path).ToHashSet();
    Dictionary<string, string> parents = ParentsOf(tree.Root);
    List<(string From, string To)> lines = parents.Select(pair => (pair.Value, pair.Key)).ToList();
    foreach (FlowTreeNode node in nodes.Where(node => node.LoopsBackTo is not null))
    {
      lines.Add((node.Path, node.LoopsBackTo!));
    }

    List<string> keys = nodes.Select(node => node.Path).ToList();
    List<(string From, string To)> changedLines = new List<(string From, string To)>();
    return Focus(keys, diffs, parents, lines, changedLines);
  }

  /// <summary>
  /// Which boxes of the world level Diffs Only hides: the open system and the external systems,
  /// joined by the links between systems.
  /// </summary>
  /// <param name="system">The system as the open plan shows it.</param>
  /// <param name="planned">The open plan's view of the system.</param>
  public static DiffFocusResult<ItemId> ForWorld(SoftwareSystem system, PlannedSystem planned)
  {
    List<ItemId> keys = system.ExternalSystems.Select(external => external.Id).Prepend(system.Id).ToList();
    HashSet<ItemId> diffs = new HashSet<ItemId>();
    PlanStatusSet systemStatus = planned.StatusOf(PlanItemRef.ForSystem(system.Id));
    if (IsDiff(systemStatus))
    {
      diffs.Add(system.Id);
    }

    foreach (ExternalSystem external in system.ExternalSystems)
    {
      PlanStatusSet externalStatus = planned.StatusOf(PlanItemRef.ForExternalSystem(external.Id));
      if (IsDiff(externalStatus))
      {
        diffs.Add(external.Id);
      }
    }

    List<Integration> links = system.Integrations
      .Where(link => IsSystemEnd(link.Source) && IsSystemEnd(link.Target))
      .ToList();

    List<(ItemId From, ItemId To)> lines = links.Select(link => (link.Source.Id!, link.Target.Id!)).ToList();
    List<(ItemId From, ItemId To)> changedLines = links
      .Where(link => IsDiff(planned.StatusOf(PlanItemRef.ForLink(link))))
      .Select(link => (link.Source.Id!, link.Target.Id!))
      .ToList();

    Dictionary<ItemId, ItemId> noHolders = new Dictionary<ItemId, ItemId>();
    return Focus(keys, diffs, noHolders, lines, changedLines);
  }

  // The shared rule over any level: diffs, the boxes a changed line joins to them, and what holds
  // them; and the primary set, which keeps only a changed line's unchanged source, not its
  // unchanged target. Every line drawn counts toward which kept boxes have left-out neighbours.
  private static DiffFocusResult<TKey> Focus<TKey>(
    IReadOnlyList<TKey> keys,
    HashSet<TKey> diffs,
    IReadOnlyDictionary<TKey, TKey> holders,
    IReadOnlyList<(TKey From, TKey To)> lines,
    IReadOnlyList<(TKey From, TKey To)> changedLines)
    where TKey : notnull
  {
    HashSet<TKey> kept = new HashSet<TKey>(diffs);
    HashSet<TKey> keptPrimary = new HashSet<TKey>(diffs);
    foreach ((TKey from, TKey to) in changedLines)
    {
      if (diffs.Contains(from))
      {
        kept.Add(to);
      }

      if (diffs.Contains(to))
      {
        kept.Add(from);
        keptPrimary.Add(from);
      }
    }

    AddHolders(kept, holders);
    AddHolders(keptPrimary, holders);
    HashSet<TKey> outside = keys.Where(key => !kept.Contains(key)).ToHashSet();
    HashSet<TKey> outsidePrimary = keys.Where(key => !keptPrimary.Contains(key)).ToHashSet();
    HashSet<TKey> withLeftOutNeighbors = KeptWithOutsideNeighbors(kept, outside, lines);
    return new DiffFocusResult<TKey>(outside, outsidePrimary, withLeftOutNeighbors);
  }

  private static void AddHolders<TKey>(HashSet<TKey> kept, IReadOnlyDictionary<TKey, TKey> holders)
    where TKey : notnull
  {
    foreach (TKey key in kept.ToList())
    {
      TKey current = key;
      while (holders.TryGetValue(current, out TKey? holder))
      {
        kept.Add(holder);
        current = holder;
      }
    }
  }

  private static HashSet<TKey> KeptWithOutsideNeighbors<TKey>(
    HashSet<TKey> kept,
    HashSet<TKey> outside,
    IReadOnlyList<(TKey From, TKey To)> lines)
    where TKey : notnull
  {
    HashSet<TKey> withLeftOutNeighbors = new HashSet<TKey>();
    foreach ((TKey from, TKey to) in lines)
    {
      if (kept.Contains(from) && outside.Contains(to))
      {
        withLeftOutNeighbors.Add(from);
      }

      if (kept.Contains(to) && outside.Contains(from))
      {
        withLeftOutNeighbors.Add(to);
      }
    }

    return withLeftOutNeighbors;
  }

  private static bool IsSystemEnd(LinkEnd end) => end.Kind == ItemKind.System || end.Kind == ItemKind.ExternalSystem;

  // A box the plan changes, or whose change no longer lines up with the code.
  private static bool IsDiff(PlanStatusSet? status)
  {
    if (status is null)
    {
      return false;
    }

    if (status.Problem is not null)
    {
      return true;
    }

    return !status.Has(PlanStatus.Unchanged);
  }

  // Each box inside an expanded box, with the box holding it.
  private static Dictionary<CodeBoxKey, CodeBoxKey> HoldersOf(IEnumerable<CodeMapBox> boxes)
  {
    Dictionary<CodeBoxKey, CodeBoxKey> holders = new Dictionary<CodeBoxKey, CodeBoxKey>();
    foreach (CodeMapBox box in AllBoxes(boxes))
    {
      foreach (CodeMapBox child in box.Children)
      {
        holders[child.Key] = box.Key;
      }
    }

    return holders;
  }

  private static IEnumerable<CodeMapBox> AllBoxes(IEnumerable<CodeMapBox> boxes)
  {
    foreach (CodeMapBox box in boxes)
    {
      yield return box;
      foreach (CodeMapBox child in AllBoxes(box.Children))
      {
        yield return child;
      }
    }
  }

  // Each node below the top, by path, with its parent's path.
  private static Dictionary<string, string> ParentsOf(FlowTreeNode root)
  {
    Dictionary<string, string> parents = new Dictionary<string, string>();
    foreach (FlowTreeNode node in AllNodes(root))
    {
      foreach (FlowTreeNode child in node.Branches.SelectMany(branch => branch.Nodes))
      {
        parents[child.Path] = node.Path;
      }
    }

    return parents;
  }

  private static IEnumerable<FlowTreeNode> AllNodes(FlowTreeNode node)
  {
    yield return node;
    foreach (FlowTreeNode child in node.Branches.SelectMany(branch => branch.Nodes))
    {
      foreach (FlowTreeNode below in AllNodes(child))
      {
        yield return below;
      }
    }
  }
}
