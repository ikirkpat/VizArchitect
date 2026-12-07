using VizArchitect.Core.Planning;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Changes a plan's ID, title, description and links; it's updated at the clock's time. The next
/// save writes its file. When the ID changes and the file is named after the old ID
/// (<c>&lt;old id&gt;.vap</c>), the file is renamed after the new one; a file named anything else
/// keeps its name.
/// </summary>
public sealed class EditPlanChange : ISystemChange
{
  private readonly string title;
  private readonly string? description;
  private readonly IReadOnlyList<string> links;
  private readonly IClock clock;

  /// <summary>
  /// Creates the change for the plan whose file is at <paramref name="place"/> now.
  /// </summary>
  public EditPlanChange(
    PlanPlace place,
    ItemId id,
    string title,
    string? description,
    IReadOnlyList<string> links,
    IClock clock)
  {
    Place = place;
    NewPlace = place;
    Id = id;
    this.title = title;
    this.description = description;
    this.links = links;
    this.clock = clock;
  }

  /// <summary>
  /// Where the plan's file is before this change.
  /// </summary>
  public PlanPlace Place { get; }

  /// <summary>
  /// Where the plan's file is after this change; set when the change is applied.
  /// </summary>
  public PlanPlace NewPlace { get; private set; }

  /// <summary>
  /// The plan's ID after this change.
  /// </summary>
  public ItemId Id { get; }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite { get; private set; } = Array.Empty<ItemRef>();

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete { get; private set; } = Array.Empty<ItemRef>();

  /// <inheritdoc />
  public ChangeSummary? Summary { get; private set; }

  /// <inheritdoc />
  public void ApplyTo(SoftwareSystem system)
  {
    Plan current = system.PlanAt(Place);
    PlanPlace newPlace = NewPlaceOf(current);
    system.EditPlan(Place, Id, title, description, links, clock.Now, newPlace);

    NewPlace = newPlace;
    FilesToWrite = new[] { ItemRef.ForPlan(newPlace) };
    if (newPlace != Place)
    {
      FilesToDelete = new[] { ItemRef.ForPlan(Place) };
    }

    Summary = ChangeSummary.ForOne(ChangeAction.PlanEdited, null, title);
  }

  private PlanPlace NewPlaceOf(Plan current)
  {
    bool isIdChanged = current.Id != Id;
    if (isIdChanged && Place.IsNamedAfter(current.Id))
    {
      return Place.RenamedFor(Id);
    }

    return Place;
  }
}
