using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Deletes a plan. The next save deletes its file.
/// </summary>
public sealed class DeletePlanChange : ISystemChange
{
  /// <summary>
  /// Creates the change.
  /// </summary>
  public DeletePlanChange(ItemId id)
  {
    Id = id;
    FilesToDelete = new[] { ItemRef.ForPlan(id) };
  }

  /// <summary>
  /// The deleted plan's ID.
  /// </summary>
  public ItemId Id { get; }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite { get; } = Array.Empty<ItemRef>();

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete { get; }

  /// <inheritdoc />
  public ChangeSummary? Summary { get; private set; }

  /// <inheritdoc />
  public void ApplyTo(SoftwareSystem system)
  {
    string title = system.PlanWithId(Id).Title;
    system.RemovePlan(Id);
    Summary = ChangeSummary.ForOne(ChangeAction.PlanDeleted, null, title);
  }
}
