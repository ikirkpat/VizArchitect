using VizArchitect.Core.Planning;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Deletes a plan. The next save deletes its file, wherever it is.
/// </summary>
public sealed class DeletePlanChange : ISystemChange
{
  /// <summary>
  /// Creates the change for the plan whose file is at <paramref name="place"/>.
  /// </summary>
  public DeletePlanChange(PlanPlace place)
  {
    Place = place;
    FilesToDelete = new[] { ItemRef.ForPlan(place) };
  }

  /// <summary>
  /// Where the deleted plan's file is.
  /// </summary>
  public PlanPlace Place { get; }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite { get; } = Array.Empty<ItemRef>();

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete { get; }

  /// <inheritdoc />
  public ChangeSummary? Summary { get; private set; }

  /// <inheritdoc />
  public void ApplyTo(SoftwareSystem system)
  {
    string title = system.PlanAt(Place).Title;
    system.RemovePlan(Place);
    Summary = ChangeSummary.ForOne(ChangeAction.PlanDeleted, null, title);
  }
}
