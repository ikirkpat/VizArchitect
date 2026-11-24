using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Systems;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Asks for a component's ID, name and description, to add a component or edit one.
/// </summary>
public class ComponentDialogViewModel : ItemDetailsDialogViewModel
{
  private readonly OpenSystem openSystem;
  private readonly ItemId? editedComponentId;

  private ComponentDialogViewModel(
    OpenSystem openSystem,
    Component? editedComponent,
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
  public static ComponentDialogViewModel ForAdd(OpenSystem openSystem)
  {
    return new ComponentDialogViewModel(openSystem, null, DialogText.AddComponentTitle);
  }

  /// <summary>
  /// A dialog that edits a component, filled in with what it has now.
  /// </summary>
  public static ComponentDialogViewModel ForEdit(OpenSystem openSystem, Component component)
  {
    return new ComponentDialogViewModel(openSystem, component, DialogText.EditComponentTitle);
  }

  /// <inheritdoc />
  protected override void Accept()
  {
    ItemId id = ItemId.Parse(IdText);
    string? optionalDescription = OptionalText(Description);

    ISystemChange change = CreateChange(id, optionalDescription);
    openSystem.Apply(change);
  }

  private ISystemChange CreateChange(ItemId id, string? optionalDescription)
  {
    if (editedComponentId is null)
    {
      return new AddComponentChange(id, Name, optionalDescription);
    }

    return new EditComponentChange(editedComponentId, id, Name, optionalDescription);
  }
}
