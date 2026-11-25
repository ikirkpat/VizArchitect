using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Systems;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Asks for a build unit's ID, name, description and code path, to add a build unit to a
/// component or edit one.
/// </summary>
public class BuildUnitDialogViewModel : ItemDetailsDialogViewModel
{
  private readonly OpenSystem openSystem;
  private readonly ItemId componentId;
  private readonly ItemId? editedBuildUnitId;

  private BuildUnitDialogViewModel(
    OpenSystem openSystem,
    ItemId componentId,
    BuildUnit? editedBuildUnit,
    IDialogService dialogs,
    string title)
    : base(
      title,
      editedBuildUnit?.Id.Value ?? string.Empty,
      editedBuildUnit?.Name ?? string.Empty,
      editedBuildUnit?.Description)
  {
    this.openSystem = openSystem;
    this.componentId = componentId;
    editedBuildUnitId = editedBuildUnit?.Id;
    CodePath = new CodePathFieldViewModel(openSystem, dialogs, editedBuildUnit?.CodePath?.Value);
  }

  /// <summary>
  /// The code path field. Blank means no code path.
  /// </summary>
  public CodePathFieldViewModel CodePath { get; }

  /// <summary>
  /// A dialog that adds a new build unit to the component with the given ID.
  /// </summary>
  public static BuildUnitDialogViewModel ForAdd(OpenSystem openSystem, ItemId componentId, IDialogService dialogs)
  {
    return new BuildUnitDialogViewModel(openSystem, componentId, null, dialogs, DialogText.AddBuildUnitTitle);
  }

  /// <summary>
  /// A dialog that edits a build unit, filled in with what it has now.
  /// </summary>
  public static BuildUnitDialogViewModel ForEdit(OpenSystem openSystem, BuildUnit buildUnit, IDialogService dialogs)
  {
    return new BuildUnitDialogViewModel(openSystem, buildUnit.ComponentId, buildUnit, dialogs, DialogText.EditBuildUnitTitle);
  }

  /// <inheritdoc />
  protected override void Accept()
  {
    ItemId id = ItemId.Parse(IdText);
    string? optionalDescription = OptionalText(Description);
    CodePath? codePath = CodePathOf(openSystem, CodePath.Text);

    ISystemChange change = CreateChange(id, optionalDescription, codePath);
    openSystem.Apply(change);
  }

  private ISystemChange CreateChange(ItemId id, string? optionalDescription, CodePath? codePath)
  {
    if (editedBuildUnitId is null)
    {
      return new AddBuildUnitChange(componentId, id, Name, optionalDescription, codePath);
    }

    return new EditBuildUnitChange(componentId, editedBuildUnitId, id, Name, optionalDescription, codePath);
  }

  /// <summary>
  /// Turns the code path field's text into a code path, or null when it's blank.
  /// </summary>
  /// <exception cref="DomainRuleException">The path can't be a code path.</exception>
  internal static CodePath? CodePathOf(OpenSystem openSystem, string text)
  {
    string? optionalText = OptionalText(text);
    if (optionalText is null)
    {
      return null;
    }

    return openSystem.CodePathFor(optionalText);
  }
}
