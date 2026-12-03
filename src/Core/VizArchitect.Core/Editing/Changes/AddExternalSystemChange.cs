using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Adds an external system. The next save writes its file.
/// </summary>
public sealed class AddExternalSystemChange : ISystemChange
{
  private readonly ItemId id;
  private readonly string name;
  private readonly string? description;

  /// <summary>
  /// Creates the change.
  /// </summary>
  public AddExternalSystemChange(ItemId id, string name, string? description)
  {
    this.id = id;
    this.name = name;
    this.description = description;
    FilesToWrite = new[] { ItemRef.ForExternalSystem(id) };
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
    system.AddExternalSystem(id, name, description);
    Summary = ChangeSummary.ForOne(ChangeAction.Added, ItemKind.ExternalSystem, name);
  }
}
