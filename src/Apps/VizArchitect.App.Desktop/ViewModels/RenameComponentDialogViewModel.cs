using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Systems;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Asks for a component's new ID and name. Its description stays as it is.
/// </summary>
public class RenameComponentDialogViewModel : RenameDialogViewModel
{
  private readonly OpenSystem openSystem;
  private readonly ItemId currentId;
  private readonly string? description;

  /// <summary>
  /// Creates the dialog for a component, filled in with its ID and name.
  /// </summary>
  public RenameComponentDialogViewModel(OpenSystem openSystem, Component component)
    : base(DialogText.RenameComponentTitle, component.Id.Value, component.Name)
  {
    this.openSystem = openSystem;
    currentId = component.Id;
    description = component.Description;
  }

  /// <inheritdoc />
  protected override void Accept()
  {
    ItemId id = ItemId.Parse(IdText);
    EditComponentChange change = new EditComponentChange(currentId, id, Name, description);
    openSystem.Apply(change);
  }
}
