using VizArchitect.Core.Planning;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Moves a plan to another file, as Save As does. The next save writes the new file; the old file
/// isn't deleted, so it stays as it was last saved.
/// </summary>
public sealed class MovePlanChange : ISystemChange
{
  /// <summary>
  /// Creates the change for the plan whose file is at <paramref name="place"/> now.
  /// </summary>
  public MovePlanChange(PlanPlace place, PlanPlace newPlace)
  {
    Place = place;
    NewPlace = newPlace;
    FilesToWrite = new[] { ItemRef.ForPlan(newPlace) };
  }

  /// <summary>
  /// Where the plan's file is before this change.
  /// </summary>
  public PlanPlace Place { get; }

  /// <summary>
  /// Where the plan's file is after this change.
  /// </summary>
  public PlanPlace NewPlace { get; }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite { get; }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete { get; } = Array.Empty<ItemRef>();

  /// <inheritdoc />
  public ChangeSummary? Summary { get; private set; }

  /// <inheritdoc />
  public void ApplyTo(SoftwareSystem system)
  {
    system.MovePlan(Place, NewPlace);
    string title = system.PlanAt(NewPlace).Title;
    Summary = ChangeSummary.ForOne(ChangeAction.PlanEdited, null, title);
  }
}
