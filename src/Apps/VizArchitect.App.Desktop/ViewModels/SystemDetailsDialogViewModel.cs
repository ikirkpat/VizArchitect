using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Systems;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Edits the open system's ID, name and description.
/// </summary>
public class SystemDetailsDialogViewModel : ItemDetailsDialogViewModel
{
  private readonly OpenSystem openSystem;

  /// <summary>
  /// Creates the dialog, filled in with the system's details as they are now.
  /// </summary>
  public SystemDetailsDialogViewModel(OpenSystem openSystem)
    : base(
      DialogText.SystemDetailsTitle,
      openSystem.System.Id.Value,
      openSystem.System.Name,
      openSystem.System.Description)
  {
    this.openSystem = openSystem;
  }

  /// <inheritdoc />
  protected override void Accept()
  {
    ItemId id = ItemId.Parse(IdText);
    string? optionalDescription = OptionalText(Description);

    EditSystemDetailsChange change = new EditSystemDetailsChange(id, Name, optionalDescription);
    openSystem.Apply(change);
  }
}
