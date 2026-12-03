using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Changes a plan's ID, title, description and links; it's updated at the clock's time. The next
/// save writes its file, and deletes the file under its old ID if the ID changed.
/// </summary>
public sealed class EditPlanChange : ISystemChange
{
  private readonly string title;
  private readonly string? description;
  private readonly IReadOnlyList<string> links;
  private readonly IClock clock;

  /// <summary>
  /// Creates the change for the plan that has <paramref name="currentId"/> now.
  /// </summary>
  public EditPlanChange(
    ItemId currentId,
    ItemId id,
    string title,
    string? description,
    IReadOnlyList<string> links,
    IClock clock)
  {
    CurrentId = currentId;
    Id = id;
    this.title = title;
    this.description = description;
    this.links = links;
    this.clock = clock;

    FilesToWrite = new[] { ItemRef.ForPlan(id) };
    if (currentId == id)
    {
      FilesToDelete = Array.Empty<ItemRef>();
    }
    else
    {
      FilesToDelete = new[] { ItemRef.ForPlan(currentId) };
    }
  }

  /// <summary>
  /// The plan's ID before this change.
  /// </summary>
  public ItemId CurrentId { get; }

  /// <summary>
  /// The plan's ID after this change; the same as <see cref="CurrentId"/> if it didn't change.
  /// </summary>
  public ItemId Id { get; }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite { get; }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete { get; }

  /// <inheritdoc />
  public ChangeSummary? Summary { get; private set; }

  /// <inheritdoc />
  public void ApplyTo(SoftwareSystem system)
  {
    system.EditPlan(CurrentId, Id, title, description, links, clock.Now);
    Summary = ChangeSummary.ForOne(ChangeAction.PlanEdited, null, title);
  }
}
