using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Where a palette draft goes once applied.
/// </summary>
/// <param name="ComponentId">For a build unit, the component that holds it; otherwise null.</param>
/// <param name="Owner">For a code item, its build unit or package; otherwise null.</param>
/// <param name="Parent">For a code item, the item it goes in, or null for the top.</param>
/// <param name="FlowMember">For a flow step, the member whose flow it goes in; otherwise null.</param>
/// <param name="FlowPlace">For a flow step, where it goes in that flow; otherwise null.</param>
/// <param name="RegionLevel">For a region, the map level it's made on; otherwise null.</param>
/// <param name="RegionSpot">For a region, where its center goes; otherwise null.</param>
/// <param name="NeedsNoDraft">Whether the drop was taken in whole, or refused, so there's no draft to show.</param>
public sealed record PlanDraftPlace(
  ItemId? ComponentId,
  CodeOwnerRef? Owner,
  CodeKey? Parent,
  CodeBoxRef? FlowMember = null,
  FlowPlace? FlowPlace = null,
  CodeScopeRef? RegionLevel = null,
  MapDropSpot? RegionSpot = null,
  bool NeedsNoDraft = false)
{
  /// <summary>A drop that needs no draft: the item was added as dropped, or can't go there.</summary>
  public static PlanDraftPlace NoDraft { get; } = new PlanDraftPlace(null, null, null, NeedsNoDraft: true);

  /// <summary>Somewhere that needs no place: the world or system level.</summary>
  public static PlanDraftPlace None { get; } = new PlanDraftPlace(null, null, null);

  /// <summary>On a component's level.</summary>
  public static PlanDraftPlace InComponent(ItemId componentId) => new PlanDraftPlace(componentId, null, null);

  /// <summary>In a build unit's or package's code, inside <paramref name="parent"/> or at the top.</summary>
  public static PlanDraftPlace InCode(CodeOwnerRef owner, CodeKey? parent) => new PlanDraftPlace(null, owner, parent);

  /// <summary>For a region: on a map level, at <paramref name="spot"/>.</summary>
  public static PlanDraftPlace ForRegion(CodeScopeRef level, MapDropSpot spot) => new PlanDraftPlace(null, null, null, RegionLevel: level, RegionSpot: spot);

  /// <summary>In a member's method flow, at <paramref name="place"/>.</summary>
  public static PlanDraftPlace InFlow(CodeBoxRef member, FlowPlace place) => new PlanDraftPlace(null, null, null, member, place);
}
