using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Sets how build units' code is grouped on the map. The next save writes the system's file.
/// </summary>
public sealed class SetCodeGroupingChange : ISystemChange
{
  private readonly CodeGrouping grouping;

  /// <summary>
  /// Creates the change.
  /// </summary>
  public SetCodeGroupingChange(CodeGrouping grouping)
  {
    this.grouping = grouping;
  }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite { get; } = new[] { ItemRef.TheSystem };

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete { get; } = Array.Empty<ItemRef>();

  /// <inheritdoc />
  public ChangeSummary? Summary { get; private set; }

  /// <inheritdoc />
  public void ApplyTo(SoftwareSystem system)
  {
    system.SetCodeGrouping(grouping);
    Summary = ChangeSummary.ForOne(ChangeAction.GroupingSet, ItemKind.System, system.Name);
  }
}
