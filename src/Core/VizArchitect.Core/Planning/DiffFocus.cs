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
/// source of a changed line into a diff box, but not the unchanged target of one from it. With Show
/// Removed off, both sets are worked out again without what the plan removes: a removed box isn't a
/// diff, and a line wholly removed or touching a removed box isn't a changed line.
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
    HashSet<CodeBoxKey> removed = boxes.Where(box => IsRemoved(box.PlanStatus)).Select(box => box.Key).ToHashSet();
    Dictionary<CodeBoxKey, CodeBoxKey> holders = HoldersOf(map.Boxes);
    List<(CodeBoxKey From, CodeBoxKey To)> lines = map.Lines.Select(line => (line.From, line.To)).ToList();

    List<ChangedLine<CodeBoxKey>> changedLines = map.Lines
      .Where(line => IsDiff(line.PlanStatus))
      .Select(line => new ChangedLine<CodeBoxKey>(line.From, line.To, line.IsWhollyRemoved))
      .ToList();

    List<CodeBoxKey> keys = boxes.Select(box => box.Key).ToList();
    LevelShape<CodeBoxKey> level = new LevelShape<CodeBoxKey>(keys, diffs, removed, holders, lines, changedLines);
    return Focus(level);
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
    HashSet<string> removed = nodes.Where(node => IsRemoved(statusOf(node))).Select(node => node.Path).ToHashSet();
    Dictionary<string, string> parents = ParentsOf(tree.Root);
    List<(string From, string To)> lines = parents.Select(pair => (pair.Value, pair.Key)).ToList();
    foreach (FlowTreeNode node in nodes.Where(node => node.LoopsBackTo is not null))
    {
      lines.Add((node.Path, node.LoopsBackTo!));
    }

    List<string> keys = nodes.Select(node => node.Path).ToList();
    List<ChangedLine<string>> changedLines = new List<ChangedLine<string>>();
    LevelShape<string> level = new LevelShape<string>(keys, diffs, removed, parents, lines, changedLines);
    return Focus(level);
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
    Dictionary<ItemId, PlanStatusSet> statuses = SystemStatusesOf(system, planned);
    HashSet<ItemId> diffs = keys.Where(key => IsDiff(statuses[key])).ToHashSet();
    HashSet<ItemId> removed = keys.Where(key => IsRemoved(statuses[key])).ToHashSet();

    List<Integration> links = system.Integrations
      .Where(link => IsSystemEnd(link.Source) && IsSystemEnd(link.Target))
      .ToList();

    List<(ItemId From, ItemId To)> lines = links.Select(link => (link.Source.Id!, link.Target.Id!)).ToList();
    List<ChangedLine<ItemId>> changedLines = ChangedLinksOf(links, planned);
    Dictionary<ItemId, ItemId> noHolders = new Dictionary<ItemId, ItemId>();
    LevelShape<ItemId> level = new LevelShape<ItemId>(keys, diffs, removed, noHolders, lines, changedLines);
    return Focus(level);
  }

  // The open system's and each external system's plan status.
  private static Dictionary<ItemId, PlanStatusSet> SystemStatusesOf(SoftwareSystem system, PlannedSystem planned)
  {
    Dictionary<ItemId, PlanStatusSet> statuses = new Dictionary<ItemId, PlanStatusSet>();
    statuses[system.Id] = planned.StatusOf(PlanItemRef.ForSystem(system.Id));
    foreach (ExternalSystem external in system.ExternalSystems)
    {
      statuses[external.Id] = planned.StatusOf(PlanItemRef.ForExternalSystem(external.Id));
    }

    return statuses;
  }

  // The links between systems the plan changes. Each is one link, so it's wholly removed when it's removed.
  private static List<ChangedLine<ItemId>> ChangedLinksOf(IEnumerable<Integration> links, PlannedSystem planned)
  {
    List<ChangedLine<ItemId>> changedLines = new List<ChangedLine<ItemId>>();
    foreach (Integration link in links)
    {
      PlanStatusSet linkStatus = planned.StatusOf(PlanItemRef.ForLink(link));
      if (!IsDiff(linkStatus))
      {
        continue;
      }

      bool isRemoved = IsRemoved(linkStatus);
      changedLines.Add(new ChangedLine<ItemId>(link.Source.Id!, link.Target.Id!, isRemoved));
    }

    return changedLines;
  }

  // The shared rule over any level, worked out with and without what the plan removes. Every
  // line drawn counts toward which kept boxes have left-out neighbours, against today's kept set.
  private static DiffFocusResult<TKey> Focus<TKey>(LevelShape<TKey> level)
    where TKey : notnull
  {
    KeptSets<TKey> kept = KeptOf(level.Diffs, level.ChangedLines, level.Holders);

    HashSet<TKey> diffsLessRemoved = level.Diffs.Where(key => !level.Removed.Contains(key)).ToHashSet();
    List<ChangedLine<TKey>> changedLinesLessRemoved = level.ChangedLines
      .Where(line => !line.IsWhollyRemoved && !level.Removed.Contains(line.From) && !level.Removed.Contains(line.To))
      .ToList();

    KeptSets<TKey> keptLessRemoved = KeptOf(diffsLessRemoved, changedLinesLessRemoved, level.Holders);

    HashSet<TKey> outside = OutsideOf(level.Keys, kept.Kept);
    HashSet<TKey> outsidePrimary = OutsideOf(level.Keys, kept.KeptPrimary);
    HashSet<TKey> outsideLessRemoved = OutsideOf(level.Keys, keptLessRemoved.Kept);
    HashSet<TKey> outsidePrimaryLessRemoved = OutsideOf(level.Keys, keptLessRemoved.KeptPrimary);
    HashSet<TKey> withLeftOutNeighbors = KeptWithOutsideNeighbors(kept.Kept, outside, level.Lines);

    return new DiffFocusResult<TKey>(
      outside,
      outsidePrimary,
      outsideLessRemoved,
      outsidePrimaryLessRemoved,
      withLeftOutNeighbors);
  }

  // Diffs, the boxes a changed line joins to them, and what holds them; and the primary set, which
  // keeps only a changed line's unchanged source, not its unchanged target.
  private static KeptSets<TKey> KeptOf<TKey>(
    HashSet<TKey> diffs,
    IReadOnlyList<ChangedLine<TKey>> changedLines,
    IReadOnlyDictionary<TKey, TKey> holders)
    where TKey : notnull
  {
    HashSet<TKey> kept = new HashSet<TKey>(diffs);
    HashSet<TKey> keptPrimary = new HashSet<TKey>(diffs);
    foreach (ChangedLine<TKey> line in changedLines)
    {
      if (diffs.Contains(line.From))
      {
        kept.Add(line.To);
      }

      if (diffs.Contains(line.To))
      {
        kept.Add(line.From);
        keptPrimary.Add(line.From);
      }
    }

    AddHolders(kept, holders);
    AddHolders(keptPrimary, holders);
    return new KeptSets<TKey>(kept, keptPrimary);
  }

  private static HashSet<TKey> OutsideOf<TKey>(IReadOnlyList<TKey> keys, HashSet<TKey> kept)
    where TKey : notnull
  {
    return keys.Where(key => !kept.Contains(key)).ToHashSet();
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

  private static bool IsRemoved(PlanStatusSet? status) => status is not null && status.Has(PlanStatus.Removed);

  /// <summary>
  /// Whether an item is a diff: the plan changes it, or its change no longer lines up with the code.
  /// </summary>
  internal static bool IsDiff(PlanStatusSet? status)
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

  // One level as the rule sees it: every box, the diff and removed boxes, what holds each box,
  // every line drawn, and the lines the plan changes.
  private sealed record LevelShape<TKey>(
    IReadOnlyList<TKey> Keys,
    HashSet<TKey> Diffs,
    HashSet<TKey> Removed,
    IReadOnlyDictionary<TKey, TKey> Holders,
    IReadOnlyList<(TKey From, TKey To)> Lines,
    IReadOnlyList<ChangedLine<TKey>> ChangedLines)
    where TKey : notnull;

  // A line the plan changes, and whether it removes every link the line stands for.
  private readonly record struct ChangedLine<TKey>(TKey From, TKey To, bool IsWhollyRemoved);

  private sealed record KeptSets<TKey>(HashSet<TKey> Kept, HashSet<TKey> KeptPrimary)
    where TKey : notnull;
}
