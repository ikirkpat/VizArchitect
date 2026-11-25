using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Systems;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Asks for a build unit's new ID and name. Its description and code path stay as they are.
/// </summary>
public class RenameBuildUnitDialogViewModel : RenameDialogViewModel
{
  private readonly OpenSystem openSystem;
  private readonly BuildUnit buildUnit;

  /// <summary>
  /// Creates the dialog for a build unit, filled in with its ID and name.
  /// </summary>
  public RenameBuildUnitDialogViewModel(OpenSystem openSystem, BuildUnit buildUnit)
    : base(DialogText.RenameBuildUnitTitle, buildUnit.Id.Value, buildUnit.Name)
  {
    this.openSystem = openSystem;
    this.buildUnit = buildUnit;
  }

  /// <inheritdoc />
  protected override void Accept()
  {
    ItemId id = ItemId.Parse(IdText);

    EditBuildUnitChange change = new EditBuildUnitChange(
      buildUnit.ComponentId,
      buildUnit.Id,
      id,
      Name,
      buildUnit.Description,
      buildUnit.CodePath);

    openSystem.Apply(change);
  }
}
