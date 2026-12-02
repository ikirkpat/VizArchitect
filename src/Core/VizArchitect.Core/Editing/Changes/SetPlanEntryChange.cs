using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Makes one edit within a plan: folds it into the plan's entries, which the actual state never
/// sees. An edit the domain rules refuse once laid over the actual state changes nothing. The next
/// save writes the plan's file.
/// </summary>
public sealed class SetPlanEntryChange : ISystemChange
{
  private readonly PlanEdit edit;
  private readonly IClock clock;

  /// <summary>
  /// Creates the change.
  /// </summary>
  /// <param name="planId">The plan.</param>
  /// <param name="edit">The edit, naming its item by its place in the shown system.</param>
  /// <param name="clock">Tells the time the plan is updated at.</param>
  public SetPlanEntryChange(ItemId planId, PlanEdit edit, IClock clock)
  {
    PlanId = planId;
    this.edit = edit;
    this.clock = clock;
    FilesToWrite = new[] { ItemRef.ForPlan(planId) };
  }

  /// <summary>
  /// The plan the edit goes into.
  /// </summary>
  public ItemId PlanId { get; }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite { get; }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete { get; } = Array.Empty<ItemRef>();

  /// <inheritdoc />
  /// <exception cref="DomainRuleException">
  /// There's no such plan, the edit changes an item the plan removes, or a rule refuses the result.
  /// </exception>
  public void ApplyTo(SoftwareSystem system)
  {
    Plan plan = system.PlanWithId(PlanId);
    PlannedSystem before = OverlayMerge.Build(system, plan);
    IReadOnlyList<PlanEntry> entries = PlanEditor.Fold(plan.Entries, edit, system, before);

    PlannedSystem after = OverlayMerge.Build(system, plan.WithEntries(entries, plan.UpdatedAt));
    RequireNoNewFlag(before, after);

    system.SetPlanEntries(PlanId, entries, clock.Now);
  }

  // Entries already flagged before the edit stay as they are; only the edit's own result can't be.
  private static void RequireNoNewFlag(PlannedSystem before, PlannedSystem after)
  {
    HashSet<PlanItemRef> flaggedBefore = before.Flags.Select(flag => flag.Entry.Item).ToHashSet();
    PlanFlag? newFlag = after.Flags.FirstOrDefault(flag => !flaggedBefore.Contains(flag.Entry.Item));
    if (newFlag is not null)
    {
      throw new DomainRuleException(newFlag.Reason);
    }
  }
}
