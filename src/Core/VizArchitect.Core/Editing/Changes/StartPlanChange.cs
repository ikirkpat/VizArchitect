using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Starts a plan, created and updated at the clock's time. The next save writes its file.
/// </summary>
public sealed class StartPlanChange : ISystemChange
{
  private readonly string title;
  private readonly string? description;
  private readonly IReadOnlyList<string> links;
  private readonly IClock clock;

  /// <summary>
  /// Creates the change.
  /// </summary>
  public StartPlanChange(ItemId id, string title, string? description, IReadOnlyList<string> links, IClock clock)
  {
    Id = id;
    this.title = title;
    this.description = description;
    this.links = links;
    this.clock = clock;
    FilesToWrite = new[] { ItemRef.ForPlan(id) };
  }

  /// <summary>
  /// The new plan's ID.
  /// </summary>
  public ItemId Id { get; }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite { get; }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete { get; } = Array.Empty<ItemRef>();

  /// <inheritdoc />
  public ChangeSummary? Summary { get; private set; }

  /// <inheritdoc />
  public void ApplyTo(SoftwareSystem system)
  {
    system.AddPlan(Id, title, description, links, clock.Now);
    Summary = ChangeSummary.ForOne(ChangeAction.PlanStarted, null, title);
  }
}
