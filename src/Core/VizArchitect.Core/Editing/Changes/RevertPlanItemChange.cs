using VizArchitect.Core.Flows;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Reverts a plan's change to one item and every change inside it, by dropping their entries.
/// Reverting the system drops every entry. Reverting a flow step also drops the planned steps
/// placed after or inside it, and the "calls" links of its member follow the uses that are left.
/// Reverting a code item's move also drops the build-unit links it added or took away.
/// The next save writes the plan's file.
/// </summary>
public sealed class RevertPlanItemChange : ISystemChange
{
  /// <summary>Why a revert of an item the plan doesn't change is refused.</summary>
  public const string NothingToRevertReason = "The plan doesn't change this item or anything inside it.";

  private readonly PlanItemRef shownPlace;
  private readonly IClock clock;

  /// <summary>
  /// Creates the change.
  /// </summary>
  /// <param name="planPlace">Where the plan's file is.</param>
  /// <param name="shownPlace">The item, at its place in the shown system.</param>
  /// <param name="clock">Tells the time the plan is updated at.</param>
  public RevertPlanItemChange(PlanPlace planPlace, PlanItemRef shownPlace, IClock clock)
  {
    PlanPlace = planPlace;
    this.shownPlace = shownPlace;
    this.clock = clock;
    FilesToWrite = new[] { ItemRef.ForPlan(planPlace) };
  }

  /// <summary>
  /// Where the file of the plan the change is reverted in is.
  /// </summary>
  public PlanPlace PlanPlace { get; }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite { get; }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete { get; } = Array.Empty<ItemRef>();

  /// <inheritdoc />
  public ChangeSummary? Summary { get; private set; }

  /// <inheritdoc />
  /// <exception cref="DomainRuleException">
  /// There's no such plan, or it doesn't change the item or anything inside it.
  /// </exception>
  public void ApplyTo(SoftwareSystem system)
  {
    Plan plan = system.PlanAt(PlanPlace);
    PlannedSystem planned = OverlayMerge.Build(system, plan);
    HashSet<PlanEntry> reverted = planned.EntriesInside(shownPlace).ToHashSet();
    if (reverted.Count == 0)
    {
      throw new DomainRuleException(NothingToRevertReason);
    }

    // The links a reverted move added or took away go with it.
    List<PlanItemRef> revertedCode = reverted.Where(entry => entry.Item.IsCodeNode).Select(entry => entry.Item).ToList();
    reverted.UnionWith(plan.Entries.Where(entry => revertedCode.Any(item => PlanEditor.TaggedWith(entry, item))));

    IReadOnlyList<PlanEntry> kept = plan.Entries.Where(entry => !reverted.Contains(entry)).ToList();
    if (reverted.Any(entry => entry.Item.IsFlowStep))
    {
      kept = WithStepsFollowing(system, plan, planned, reverted);
    }

    system.SetPlanEntries(PlanPlace, kept, clock.Now);

    string name = PlanItemNames.Of(shownPlace, planned.Shown);
    ItemKind? kind = shownPlace.IsLink ? null : shownPlace.Kind;
    Summary = ChangeSummary.ForOne(ChangeAction.Reverted, kind, name);
  }

  // The kept entries once steps that only fit next to a reverted step are reverted too, and the
  // members' calls links follow the uses left in their flows.
  private static IReadOnlyList<PlanEntry> WithStepsFollowing(SoftwareSystem system, Plan plan, PlannedSystem before, HashSet<PlanEntry> reverted)
  {
    HashSet<PlanEntry> flaggedBefore = before.Flags.Select(flag => flag.Entry).ToHashSet();
    while (true)
    {
      List<PlanEntry> kept = plan.Entries.Where(entry => !reverted.Contains(entry)).ToList();
      PlannedSystem after = OverlayMerge.Build(system, plan.WithEntries(kept, plan.UpdatedAt));
      List<PlanEntry> newlyFlagged = after.Flags
        .Select(flag => flag.Entry)
        .Where(entry => entry.Item.IsFlowStep && !flaggedBefore.Contains(entry))
        .ToList();
      if (newlyFlagged.Count > 0)
      {
        reverted.UnionWith(newlyFlagged);
        continue;
      }

      IReadOnlyList<PlanEntry> result = kept;
      foreach (PlanItemRef step in reverted.Where(entry => entry.Item.IsFlowStep).Select(entry => entry.Item).DistinctBy(item => (item.CodeOwner, item.CodeKey)))
      {
        result = PlanEditor.FollowCallsLinks(result, step.CodeOwner!, step.CodeKey!, CountsOf(step, before, after), after);
      }

      return result;
    }
  }

  // How often the member's flow uses each member before and after the revert.
  private static IEnumerable<FlowUseCount> CountsOf(PlanItemRef step, PlannedSystem before, PlannedSystem after)
  {
    CodeOwner owner = step.CodeOwner!;
    CodeKey member = step.CodeKey!;
    IEnumerable<LinkEnd> usedBefore = before.Shown.FlowOf(owner, member) is MethodFlow beforeFlow ? FlowUses.UsedBy(beforeFlow) : Array.Empty<LinkEnd>();
    IEnumerable<LinkEnd> usedAfter = after.Shown.FlowOf(owner, member) is MethodFlow afterFlow ? FlowUses.UsedBy(afterFlow) : Array.Empty<LinkEnd>();
    return usedBefore.Concat(usedAfter).Distinct().Select(used => new FlowUseCount(
      used,
      PlanEditor.UsesIn(before.Shown, owner, member, used),
      PlanEditor.UsesIn(after.Shown, owner, member, used)));
  }
}
