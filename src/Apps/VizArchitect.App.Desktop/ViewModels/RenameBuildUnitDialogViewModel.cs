using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Asks for a build unit's new ID and name. Its description and code path stay as they are.
/// </summary>
public class RenameBuildUnitDialogViewModel : RenameDialogViewModel
{
  private readonly IOpenSystem openSystem;
  private readonly BuildUnitDto buildUnit;

  /// <summary>
  /// Creates the dialog for a build unit, filled in with its ID and name.
  /// </summary>
  public RenameBuildUnitDialogViewModel(IOpenSystem openSystem, BuildUnitDto buildUnit)
    : base(DialogText.RenameBuildUnitTitle, buildUnit.Id.Value, buildUnit.Name)
  {
    this.openSystem = openSystem;
    this.buildUnit = buildUnit;
  }

  /// <inheritdoc />
  protected override void Accept()
  {
    ItemId id = ItemId.Parse(IdText);

    openSystem.EditBuildUnit(
      buildUnit.ComponentId,
      buildUnit.Id,
      id,
      Name,
      buildUnit.Description,
      buildUnit.CodePath,
      buildUnit.LanguageAdapterId);
  }
}
