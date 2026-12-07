using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Makes one edit within a plan, or several as one change: folds each into the plan's entries,
/// which the actual state never sees. An edit the domain rules refuse once laid over the actual
/// state changes nothing. The next save writes the plan's file.
/// </summary>
public sealed class SetPlanEntryChange : ISystemChange
{
  private readonly IReadOnlyList<PlanEdit> edits;
  private readonly IClock clock;
  private readonly ChangeSummary? summary;

  /// <summary>
  /// Creates the change.
  /// </summary>
  /// <param name="planPlace">Where the plan's file is.</param>
  /// <param name="edit">The edit, naming its item by its place in the shown system.</param>
  /// <param name="clock">Tells the time the plan is updated at.</param>
  public SetPlanEntryChange(PlanPlace planPlace, PlanEdit edit, IClock clock)
    : this(planPlace, new[] { edit }, clock, null)
  {
  }

  /// <summary>
  /// Creates a change that makes several edits at once, as one step.
  /// </summary>
  /// <param name="planPlace">Where the plan's file is.</param>
  /// <param name="edits">The edits, in order, each naming its item by its place in the shown system.</param>
  /// <param name="clock">Tells the time the plan is updated at.</param>
  /// <param name="summary">What the edits do together; null sums up the first one.</param>
  public SetPlanEntryChange(PlanPlace planPlace, IReadOnlyList<PlanEdit> edits, IClock clock, ChangeSummary? summary)
  {
    PlanPlace = planPlace;
    this.edits = edits;
    this.clock = clock;
    this.summary = summary;
    FilesToWrite = new[] { ItemRef.ForPlan(planPlace) };
  }

  /// <summary>
  /// Where the file of the plan the edit goes into is.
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
  /// There's no such plan, the edit changes an item the plan removes, or a rule refuses the result.
  /// </exception>
  public void ApplyTo(SoftwareSystem system)
  {
    Plan plan = system.PlanAt(PlanPlace);
    PlannedSystem before = OverlayMerge.Build(system, plan);
    PlannedSystem current = before;
    IReadOnlyList<PlanEntry> entries = plan.Entries;
    foreach (PlanEdit edit in edits)
    {
      entries = PlanEditor.Fold(entries, edit, system, current);
      current = OverlayMerge.Build(system, plan.WithEntries(entries, plan.UpdatedAt));
    }

    RequireNoNewFlag(before, current);

    system.SetPlanEntries(PlanPlace, entries, clock.Now);
    Summary = summary ?? ChangeSummary.ForPlanEdit(edits[0], before.Shown, current.Shown);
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
