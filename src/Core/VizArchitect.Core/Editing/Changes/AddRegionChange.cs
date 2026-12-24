using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Adds a region with nothing in it. The next save writes its file.
/// </summary>
public sealed class AddRegionChange : ISystemChange
{
  private readonly Region region;

  /// <summary>
  /// Creates the change.
  /// </summary>
  /// <param name="region">The region to add.</param>
  public AddRegionChange(Region region)
  {
    this.region = region;
    FilesToWrite = new[] { ItemRef.ForRegion(region.Id) };
  }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite { get; }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete { get; } = Array.Empty<ItemRef>();

  /// <inheritdoc />
  public ChangeSummary? Summary { get; private set; }

  /// <inheritdoc />
  public void ApplyTo(SoftwareSystem system)
  {
    system.AddRegion(region);
    Summary = ChangeSummary.ForOne(ChangeAction.Added, ItemKind.Region, region.Name);
  }
}
