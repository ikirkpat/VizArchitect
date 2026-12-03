using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Changes the system's ID, name and description. The next save writes the system's file, and
/// every component's and external system's file too if the ID changed, since each records its
/// owner's ID.
/// </summary>
public sealed class EditSystemDetailsChange : ISystemChange
{
  private readonly string name;
  private readonly string? description;
  private IReadOnlyList<ItemRef> filesToWrite = Array.Empty<ItemRef>();

  /// <summary>
  /// Creates the change.
  /// </summary>
  public EditSystemDetailsChange(ItemId id, string name, string? description)
  {
    Id = id;
    this.name = name;
    this.description = description;
  }

  /// <summary>
  /// The system's ID before this change, once it has been applied; null until then.
  /// </summary>
  public ItemId? PreviousId { get; private set; }

  /// <summary>
  /// The system's ID after this change; the same as <see cref="PreviousId"/> if it didn't change.
  /// </summary>
  public ItemId Id { get; }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite => filesToWrite;

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete { get; } = Array.Empty<ItemRef>();

  /// <inheritdoc />
  public ChangeSummary? Summary { get; private set; }

  /// <inheritdoc />
  public void ApplyTo(SoftwareSystem system)
  {
    ItemId previousId = system.Id;
    string oldName = system.Name;
    system.EditDetails(Id, name, description);
    Summary = ChangeSummary.ForEdit(ItemKind.System, oldName, name);

    PreviousId = previousId;
    bool isIdChanging = previousId != Id;
    filesToWrite = FilesWritten(system, isIdChanging);
  }

  private static IReadOnlyList<ItemRef> FilesWritten(SoftwareSystem system, bool isIdChanging)
  {
    List<ItemRef> files = new List<ItemRef> { ItemRef.TheSystem };
    if (isIdChanging)
    {
      files.AddRange(system.Components.Select(component => ItemRef.ForComponent(component.Id)));
      files.AddRange(system.ExternalSystems.Select(externalSystem => ItemRef.ForExternalSystem(externalSystem.Id)));
    }

    return files;
  }
}
