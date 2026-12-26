using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning.Feedback;

/// <summary>
/// Looks up each node and line a thread's comment is on in the system as the open plan shows it
/// now. A node is found under the name it was saved with; one the plan moved or renamed since isn't,
/// and one the plan removes is, since it's still drawn. A line is found when both its boxes are, and
/// a link between them is drawn as that line: the link itself, or a link inside them that rolls up
/// into the line's pattern. Read only.
/// </summary>
public sealed class ThreadResolver
{
  private readonly SoftwareSystem shown;
  private readonly CodeIndex index;

  /// <summary>
  /// Creates a resolver over the shown system.
  /// </summary>
  /// <param name="shown">The system as the open plan shows it.</param>
  /// <param name="index">The shown system's code, indexed.</param>
  public ThreadResolver(SoftwareSystem shown, CodeIndex index)
  {
    this.shown = shown;
    this.index = index;
  }

  /// <summary>
  /// The thread's targets that are found now, in the order they were saved.
  /// </summary>
  public IReadOnlyList<NoteTarget> FoundTargets(NoteThread thread)
  {
    return thread.Place.Targets.Where(Finds).ToList();
  }

  /// <summary>
  /// Each thread with only its targets found now. A thread is left out when it's out of date: an
  /// on-node thread with no target found, or an inside thread whose scope isn't found. A thread
  /// inside the world view is always kept.
  /// </summary>
  public IReadOnlyList<NoteThread> Resolve(IReadOnlyList<NoteThread> threads)
  {
    List<NoteThread> resolved = new List<NoteThread>();
    foreach (NoteThread thread in threads)
    {
      if (ResolvedOf(thread) is NoteThread found)
      {
        resolved.Add(found);
      }
    }

    return resolved;
  }

  /// <summary>
  /// Where a comment is made, with each code node named by its kind in the code now. A front end
  /// may not know a node's kind (a namespace, type or member); naming it by the code's own kind
  /// makes every app name it the same way, so threads on it are found and matched.
  /// </summary>
  public ThreadPlace Normalized(ThreadPlace place)
  {
    if (place.Inside is PlanItemRef scope)
    {
      PlanItemRef normalScope = Normalized(scope);
      return ThreadPlace.InsideOf(normalScope);
    }

    List<NoteTarget> targets = place.Targets.Select(Normalized).ToList();
    return place.WithTargets(targets);
  }

  /// <summary>
  /// The node or line, with each code node named by its kind in the code now.
  /// </summary>
  public NoteTarget Normalized(NoteTarget target)
  {
    if (target.Line is NoteLine line)
    {
      PlanItemRef from = Normalized(line.From);
      PlanItemRef to = Normalized(line.To);
      return NoteTarget.ForLine(line with { From = from, To = to });
    }

    PlanItemRef item = Normalized(target.Item!);
    return NoteTarget.ForItem(item);
  }

  /// <summary>
  /// Whether the node or line is found now.
  /// </summary>
  public bool Finds(NoteTarget target)
  {
    if (target.Line is not null)
    {
      return FindsLine(target.Line);
    }

    return FindsItem(target.Item!);
  }

  /// <summary>
  /// Whether the node is found now.
  /// </summary>
  public bool FindsItem(PlanItemRef item)
  {
    if (item.IsFlowStep)
    {
      return shown.FlowStepOf(item.CodeOwner!, item.CodeKey!, item.StepKey!) is not null;
    }

    if (item.IsCodeNode)
    {
      return index.NodeOf(item.CodeOwner!, item.CodeKey!) is not null;
    }

    if (item.Kind == ItemKind.ExternalPackage)
    {
      return index.Has(item.CodeOwner!);
    }

    return shown.HasItem(item);
  }

  // A code node takes its kind from the code; anything else, or a node not found, stays as named.
  private PlanItemRef Normalized(PlanItemRef item)
  {
    if (!item.IsCodeNode || index.NodeOf(item.CodeOwner!, item.CodeKey!) is not CodeNode node)
    {
      return item;
    }

    ItemKind kind = SoftwareSystem.ItemKindOf(node.Kind);
    return PlanItemRef.ForCode(kind, item.CodeOwner!, item.CodeKey!);
  }

  // The thread with only its found targets, or null when it's out of date.
  private NoteThread? ResolvedOf(NoteThread thread)
  {
    ThreadPlace place = thread.Place;
    if (place.IsInsideWorld)
    {
      return thread;
    }

    if (place.Inside is not null)
    {
      return FindsItem(place.Inside) ? thread : null;
    }

    IReadOnlyList<NoteTarget> found = FoundTargets(thread);
    if (found.Count == 0)
    {
      return null;
    }

    return thread with { Place = place.WithTargets(found) };
  }

  private bool FindsLine(NoteLine line)
  {
    if (!FindsItem(line.From) || !FindsItem(line.To))
    {
      return false;
    }

    return shown.AllLinks().Any(link => IsDrawnAs(link, line));
  }

  // A link is drawn as the line when it joins the line's own two boxes under the line's pattern,
  // or when its ends are inside those boxes and it rolls up into the line's pattern between them.
  private bool IsDrawnAs(Integration link, NoteLine line)
  {
    PlanItemRef source = PlanItemRef.ForEnd(link.Source);
    PlanItemRef target = PlanItemRef.ForEnd(link.Target);
    if (source == line.From && target == line.To)
    {
      return link.PatternId == line.PatternId;
    }

    if (!IsAtOrInside(source, line.From) || !IsAtOrInside(target, line.To))
    {
      return false;
    }

    IntegrationPattern? rolledUp = IntegrationCatalog.BuiltIn.RollUpFor(link.PatternId, line.From.Kind, line.To.Kind);
    return rolledUp?.Id == line.PatternId;
  }

  private bool IsAtOrInside(PlanItemRef end, PlanItemRef box)
  {
    if (end == box || end.IsUnder(box))
    {
      return true;
    }

    if (box.IsCodeNode)
    {
      return IsInsideCodeNode(end, box);
    }

    if (box.Kind == ItemKind.PackageGroup)
    {
      return IsInsidePackageGroup(end, box.Id!);
    }

    return box.Kind == ItemKind.Region && IsInsideRegion(end, box.Id!);
  }

  private bool IsInsideRegion(PlanItemRef end, ItemId regionId)
  {
    if (end.Kind == ItemKind.Region)
    {
      return new RegionNesting(shown.Regions).IsNestedIn(end.Id!, regionId);
    }

    return end.ToNode() is PlacedNode node && shown.IsInRegion(node, regionId);
  }

  private bool IsInsideCodeNode(PlanItemRef end, PlanItemRef box)
  {
    if (!end.IsCodeNode || end.CodeOwner != box.CodeOwner)
    {
      return false;
    }

    return index.AncestorsOf(end.CodeOwner!, end.CodeKey!, PlanItemRef.RecordedGrouping).Contains(box.CodeKey!);
  }

  private bool IsInsidePackageGroup(PlanItemRef end, ItemId groupId)
  {
    if (end.CodeOwner?.PackageKey is not string packageKey)
    {
      return false;
    }

    ExternalPackage? package = shown.ExternalPackages.FirstOrDefault(each => each.Key == packageKey);
    if (package is null)
    {
      return false;
    }

    return shown.GroupOfPackage(package.Name)?.Id == groupId;
  }
}
