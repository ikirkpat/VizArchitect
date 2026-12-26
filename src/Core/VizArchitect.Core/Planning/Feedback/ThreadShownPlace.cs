using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning.Feedback;

/// <summary>
/// The map view a thread's comment marker is drawn in, named by what the view looks into: for an
/// on-node comment, where its first target sits among its neighbors (a node's parent, a flow step's
/// member, a line's ends' nearest shared parent, the level a region is drawn on); for an inside comment, the node it's inside; and
/// null for the world view.
/// </summary>
public static class ThreadShownPlace
{
  /// <summary>
  /// The view a thread shows in, or null for the world view.
  /// </summary>
  /// <param name="place">Where the comment was made, with only the targets found now.</param>
  /// <param name="system">The system as the plan shows it.</param>
  /// <param name="grouping">How build units' code is grouped in the views.</param>
  public static PlanItemRef? For(ThreadPlace place, SoftwareSystem system, CodeGrouping grouping = PlanItemRef.RecordedGrouping)
  {
    if (place.IsInsideWorld)
    {
      return null;
    }

    if (place.Inside is PlanItemRef inside)
    {
      return inside;
    }

    NoteTarget? first = place.Targets.FirstOrDefault();
    if (first is null)
    {
      return null;
    }

    if (first.Line is NoteLine line)
    {
      return SharedParentOf(line, system, grouping);
    }

    return ViewHolding(first.Item!, system, grouping);
  }

  // The view a node is drawn in: the world for the system and external systems, its parent for
  // the rest.
  private static PlanItemRef? ViewHolding(PlanItemRef item, SoftwareSystem system, CodeGrouping grouping)
  {
    if (item.Kind is ItemKind.System or ItemKind.ExternalSystem)
    {
      return null;
    }

    return item.Kind == ItemKind.Region ? ViewDrawing(item.Id!, system) : item.ParentOf(system, grouping);
  }

  // The level a region is drawn on, by the item it shows the inside of; null for the world view.
  private static PlanItemRef? ViewDrawing(ItemId regionId, SoftwareSystem system)
  {
    MapLevelKey level = RegionLevels.LevelShowing(regionId, system);
    if (level.IsWorld)
    {
      return null;
    }

    if (level.ComponentId is not null)
    {
      return PlanItemRef.ForComponent(level.ComponentId);
    }

    if (level.Owner is null)
    {
      return PlanItemRef.ForSystem(system.Id);
    }

    CodeNode? node = level.Key is null ? null : system.CodeNodeOf(level.Owner, level.Key);
    return node is null ? PlanItemRef.ForOwner(level.Owner) : PlanItemRef.ForCode(SoftwareSystem.ItemKindOf(node.Kind), level.Owner, node.Key);
  }

  // The nearest view holding both ends of a line, or null for the world view.
  private static PlanItemRef? SharedParentOf(NoteLine line, SoftwareSystem system, CodeGrouping grouping)
  {
    PlanItemRef? region = new[] { line.From, line.To }.FirstOrDefault(end => end.Kind == ItemKind.Region);
    if (region is not null)
    {
      return ViewDrawing(region.Id!, system);
    }

    PlanItemRef? candidate = ViewHolding(line.From, system, grouping);
    while (candidate is not null && !line.To.IsInside(candidate, system, grouping))
    {
      candidate = candidate.ParentOf(system, grouping);
    }

    return candidate;
  }
}
