using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Edit Code: changes only where a build unit's code is. Its ID, name and description stay as they
/// are.
/// </summary>
public class CodePathDialogViewModel : RuleCheckedDialogViewModel
{
  private readonly IOpenSystem openSystem;
  private readonly BuildUnitDto buildUnit;

  /// <summary>
  /// Creates the dialog for a build unit, filled in with its code path.
  /// </summary>
  public CodePathDialogViewModel(IOpenSystem openSystem, BuildUnitDto buildUnit, IDialogService dialogs)
  {
    this.openSystem = openSystem;
    this.buildUnit = buildUnit;
    CodePath = new CodePathFieldViewModel(openSystem, dialogs, buildUnit.CodePath?.Value);
  }

  /// <summary>
  /// The dialog's title.
  /// </summary>
  public string Title => DialogText.EditCodeTitle;

  /// <summary>
  /// The code path field. Blank means no code path.
  /// </summary>
  public CodePathFieldViewModel CodePath { get; }

  /// <inheritdoc />
  protected override void Accept()
  {
    CodePath? codePath = BuildUnitDialogViewModel.CodePathOf(openSystem, CodePath.Text);

    openSystem.EditBuildUnit(
      buildUnit.ComponentId,
      buildUnit.Id,
      buildUnit.Id,
      buildUnit.Name,
      buildUnit.Description,
      codePath,
      buildUnit.LanguageAdapterId);
  }
}
