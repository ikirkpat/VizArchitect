using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Adds a build unit to a component. The next save writes its file.
/// </summary>
public sealed class AddBuildUnitChange : ISystemChange
{
  private readonly ItemId componentId;
  private readonly ItemId id;
  private readonly string name;
  private readonly string? description;
  private readonly CodePath? codePath;
  private readonly ItemId? languageAdapterId;

  /// <summary>
  /// Creates the change.
  /// </summary>
  public AddBuildUnitChange(
    ItemId componentId,
    ItemId id,
    string name,
    string? description,
    CodePath? codePath,
    ItemId? languageAdapterId = null)
  {
    this.componentId = componentId;
    this.id = id;
    this.name = name;
    this.description = description;
    this.codePath = codePath;
    this.languageAdapterId = languageAdapterId;
    FilesToWrite = new[] { ItemRef.ForBuildUnit(componentId, id) };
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
    system.AddBuildUnit(componentId, id, name, description, codePath, languageAdapterId);
    Summary = ChangeSummary.ForOne(ChangeAction.Added, ItemKind.BuildUnit, name);
  }
}
