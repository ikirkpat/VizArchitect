using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning;

/// <summary>
/// Opens the open plan's diff boxes on a code level, as if the user opened each by hand: every
/// closed box, at any depth, that has contents and a diff plan status (<see cref="DiffFocus.IsDiff"/>).
/// Opening a box shows what's inside it, which may hold more diff boxes, so it builds the level
/// again and repeats until none is left. Each box is tried once, since one with nothing to show on
/// the level stays closed. With starting boxes, it only opens the diff boxes that
/// hold something <see cref="ConnectionTrace"/> reaches from them, and names the boxes on the
/// level that are or hold a reached item: the call stack. It never closes a box. Read only.
/// </summary>
public static class DiffOpening
{
  /// <summary>
  /// Builds the level a query asks for, with its diff boxes opened.
  /// </summary>
  /// <param name="shown">The open plan's shown system.</param>
  /// <param name="index">The shown system's code, indexed.</param>
  /// <param name="query">The level asked for, with the boxes already open and collapsed.</param>
  /// <param name="markedNew">The build units generating marked new.</param>
  /// <param name="planned">The open plan's planned system.</param>
  /// <param name="starting">
  /// The boxes to trace links from; empty to open every diff box.
  /// </param>
  /// <exception cref="Domain.Common.DomainRuleException">The scope isn't there.</exception>
  public static DiffOpeningResult Open(
    SoftwareSystem shown,
    CodeIndex index,
    CodeMapQuery query,
    IReadOnlyCollection<BuildUnitKey> markedNew,
    PlannedSystem planned,
    IReadOnlyCollection<CodeBoxKey> starting)
  {
    ReachedItems? reached = ReachedFrom(shown, index, query, planned, starting);
    Func<CodeMapBox, bool> isToOpen = ToOpen(reached);
    HashSet<CodeBoxKey> tried = new HashSet<CodeBoxKey>();
    List<CodeBoxKey> opened = new List<CodeBoxKey>();
    CodeMapQuery current = query;
    CodeMap map = CodeMapBuilder.Build(shown, index, current, markedNew, planned);
    List<CodeBoxKey> closed = BoxesWhere(map, isToOpen).Where(tried.Add).ToList();
    while (closed.Count > 0)
    {
      opened.AddRange(closed);
      current = WithOpened(current, closed);
      map = CodeMapBuilder.Build(shown, index, current, markedNew, planned);
      closed = BoxesWhere(map, isToOpen).Where(tried.Add).ToList();
    }

    List<CodeBoxKey> callStack = CallStackOf(map, reached);
    return new DiffOpeningResult(map, opened, callStack);
  }

  // The items reached from the starting boxes, traced once; null with no starting boxes.
  private static ReachedItems? ReachedFrom(
    SoftwareSystem shown,
    CodeIndex index,
    CodeMapQuery query,
    PlannedSystem planned,
    IReadOnlyCollection<CodeBoxKey> starting)
  {
    if (starting.Count == 0)
    {
      return null;
    }

    Func<CodeBoxKey, bool> isDiff = item => IsDiffItem(index, planned, item);
    return ConnectionTrace.From(shown, index, starting, query.Grouping, isDiff);
  }

  // Which boxes to open: every closed diff box, or with starting boxes, only those holding
  // something reached from them.
  private static Func<CodeMapBox, bool> ToOpen(ReachedItems? reached)
  {
    if (reached is null)
    {
      return IsClosedDiff;
    }

    return box => IsClosedDiff(box) && reached.Holds(box);
  }

  // The boxes on the map that are or hold a reached item; none with no starting boxes.
  private static List<CodeBoxKey> CallStackOf(CodeMap map, ReachedItems? reached)
  {
    if (reached is null)
    {
      return new List<CodeBoxKey>();
    }

    return BoxesWhere(map, reached.Holds);
  }

  // Whether a node or build unit the trace meets is a diff item under the plan. A node the index
  // doesn't have isn't one.
  private static bool IsDiffItem(CodeIndex index, PlannedSystem planned, CodeBoxKey item)
  {
    CodeOwner owner = item.Owner;
    if (item.Key is null)
    {
      PlanItemRef buildUnit = PlanItemRef.ForBuildUnit(owner.ComponentId!, owner.BuildUnitId!);
      PlanStatusSet buildUnitStatus = planned.StatusOf(buildUnit);
      return DiffFocus.IsDiff(buildUnitStatus);
    }

    CodeNode? node = index.NodeOf(owner, item.Key);
    if (node is null)
    {
      return false;
    }

    ItemKind kind = SoftwareSystem.ItemKindOf(node.Kind);
    PlanItemRef code = PlanItemRef.ForCode(kind, owner, item.Key);
    PlanStatusSet codeStatus = planned.StatusOf(code);
    return DiffFocus.IsDiff(codeStatus);
  }

  // Every box that matches, at any depth, outermost first.
  private static List<CodeBoxKey> BoxesWhere(CodeMap map, Func<CodeMapBox, bool> isMatch)
  {
    List<CodeBoxKey> found = new List<CodeBoxKey>();
    Queue<CodeMapBox> waiting = new Queue<CodeMapBox>(map.Boxes);
    while (waiting.Count > 0)
    {
      CodeMapBox box = waiting.Dequeue();
      if (isMatch(box))
      {
        found.Add(box.Key);
      }

      foreach (CodeMapBox child in box.Children)
      {
        waiting.Enqueue(child);
      }
    }

    return found;
  }

  private static bool IsClosedDiff(CodeMapBox box) => !box.IsExpanded && box.CanExpand && DiffFocus.IsDiff(box.PlanStatus);

  // The query with the boxes added to the open ones and taken out of the collapsed ones.
  private static CodeMapQuery WithOpened(CodeMapQuery query, IReadOnlyCollection<CodeBoxKey> boxes)
  {
    List<CodeBoxKey> expanded = query.Expanded.Concat(boxes).ToList();
    List<CodeBoxKey> collapsed = (query.Collapsed ?? Array.Empty<CodeBoxKey>()).Except(boxes).ToList();

    return query with { Expanded = expanded, Collapsed = collapsed };
  }
}
