using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Removes a build unit from its component, with its links. The next save deletes its file and
/// rewrites the files of build units whose links pointed at it.
/// </summary>
public sealed class RemoveBuildUnitChange : ISystemChange
{
  private readonly ItemId componentId;
  private readonly ItemId id;
  private IReadOnlyList<ItemRef> filesToWrite = Array.Empty<ItemRef>();

  /// <summary>
  /// Creates the change.
  /// </summary>
  public RemoveBuildUnitChange(ItemId componentId, ItemId id)
  {
    this.componentId = componentId;
    this.id = id;
    FilesToDelete = new[] { ItemRef.ForBuildUnit(componentId, id) };
  }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite => filesToWrite;

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete { get; }

  /// <inheritdoc />
  public void ApplyTo(SoftwareSystem system)
  {
    BuildUnitRef removed = new BuildUnitRef(componentId, id);
    IReadOnlyList<BuildUnitRef> sources = system.SourcesLinkingTo(removed);
    system.RemoveBuildUnit(componentId, id);

    filesToWrite = LinkFiles.Of(sources);
  }
}
