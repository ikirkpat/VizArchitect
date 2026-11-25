using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Asks for a component's ID, name and description, to add a component or edit one.
/// </summary>
public class ComponentDialogViewModel : ItemDetailsDialogViewModel
{
  private readonly IOpenSystem openSystem;
  private readonly ItemId? editedComponentId;

  private ComponentDialogViewModel(
    IOpenSystem openSystem,
    ComponentDto? editedComponent,
    string title)
    : base(
      title,
      editedComponent?.Id.Value ?? string.Empty,
      editedComponent?.Name ?? string.Empty,
      editedComponent?.Description)
  {
    this.openSystem = openSystem;
    editedComponentId = editedComponent?.Id;
  }

  /// <summary>
  /// A dialog that adds a new component.
  /// </summary>
  public static ComponentDialogViewModel ForAdd(IOpenSystem openSystem)
  {
    return new ComponentDialogViewModel(openSystem, null, DialogText.AddComponentTitle);
  }

  /// <summary>
  /// A dialog that edits a component, filled in with what it has now.
  /// </summary>
  public static ComponentDialogViewModel ForEdit(IOpenSystem openSystem, ComponentDto component)
  {
    return new ComponentDialogViewModel(openSystem, component, DialogText.EditComponentTitle);
  }

  /// <inheritdoc />
  protected override void Accept()
  {
    ItemId id = ItemId.Parse(IdText);
    string? optionalDescription = OptionalText(Description);

    if (editedComponentId is null)
    {
      openSystem.AddComponent(id, Name, optionalDescription);
      return;
    }

    openSystem.EditComponent(editedComponentId, id, Name, optionalDescription);
  }
}
