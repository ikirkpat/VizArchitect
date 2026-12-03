using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Reverts a plan's change to one item and every change inside it, by dropping their entries.
/// Reverting the system drops every entry. The next save writes the plan's file.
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
  /// <param name="planId">The plan.</param>
  /// <param name="shownPlace">The item, at its place in the shown system.</param>
  /// <param name="clock">Tells the time the plan is updated at.</param>
  public RevertPlanItemChange(ItemId planId, PlanItemRef shownPlace, IClock clock)
  {
    PlanId = planId;
    this.shownPlace = shownPlace;
    this.clock = clock;
    FilesToWrite = new[] { ItemRef.ForPlan(planId) };
  }

  /// <summary>
  /// The plan the change is reverted in.
  /// </summary>
  public ItemId PlanId { get; }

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
    Plan plan = system.PlanWithId(PlanId);
    PlannedSystem planned = OverlayMerge.Build(system, plan);
    HashSet<PlanEntry> reverted = planned.EntriesInside(shownPlace).ToHashSet();
    if (reverted.Count == 0)
    {
      throw new DomainRuleException(NothingToRevertReason);
    }

    List<PlanEntry> kept = plan.Entries.Where(entry => !reverted.Contains(entry)).ToList();
    system.SetPlanEntries(PlanId, kept, clock.Now);

    string name = PlanItemNames.Of(shownPlace, planned.Shown);
    ItemKind? kind = shownPlace.IsLink ? null : shownPlace.Kind;
    Summary = ChangeSummary.ForOne(ChangeAction.Reverted, kind, name);
  }
}
