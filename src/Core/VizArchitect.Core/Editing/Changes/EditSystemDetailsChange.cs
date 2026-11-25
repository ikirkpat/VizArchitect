using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Changes the system's ID, name and description. The next save writes the system's file, and
/// every component's file too if the ID changed, since each records its owner's ID.
/// </summary>
public sealed class EditSystemDetailsChange : ISystemChange
{
  private readonly ItemId id;
  private readonly string name;
  private readonly string? description;
  private IReadOnlyList<ItemRef> filesToWrite = Array.Empty<ItemRef>();

  /// <summary>
  /// Creates the change.
  /// </summary>
  public EditSystemDetailsChange(ItemId id, string name, string? description)
  {
    this.id = id;
    this.name = name;
    this.description = description;
  }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite => filesToWrite;

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete { get; } = Array.Empty<ItemRef>();

  /// <inheritdoc />
  public void ApplyTo(SoftwareSystem system)
  {
    bool isIdChanging = system.Id != id;
    system.EditDetails(id, name, description);

    filesToWrite = FilesWritten(system, isIdChanging);
  }

  private static IReadOnlyList<ItemRef> FilesWritten(SoftwareSystem system, bool isIdChanging)
  {
    List<ItemRef> files = new List<ItemRef> { ItemRef.TheSystem };
    if (isIdChanging)
    {
      files.AddRange(system.Components.Select(component => ItemRef.ForComponent(component.Id)));
    }

    return files;
  }
}
