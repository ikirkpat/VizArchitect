using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Asks for a build unit's ID, name, description and code path, to add a build unit to a
/// component or edit one.
/// </summary>
public class BuildUnitDialogViewModel : ItemDetailsDialogViewModel
{
  private readonly IOpenSystem openSystem;
  private readonly ItemId componentId;
  private readonly ItemId? editedBuildUnitId;

  private BuildUnitDialogViewModel(
    IOpenSystem openSystem,
    ItemId componentId,
    BuildUnitDto? editedBuildUnit,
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
  /// The ID of the build unit added, once an Add dialog's OK has added it; otherwise null.
  /// </summary>
  public ItemId? AddedId { get; private set; }

  /// <summary>
  /// A dialog that adds a new build unit to the component with the given ID.
  /// </summary>
  public static BuildUnitDialogViewModel ForAdd(IOpenSystem openSystem, ItemId componentId, IDialogService dialogs)
  {
    return new BuildUnitDialogViewModel(openSystem, componentId, null, dialogs, DialogText.AddBuildUnitTitle);
  }

  /// <summary>
  /// A dialog that edits a build unit, filled in with what it has now.
  /// </summary>
  public static BuildUnitDialogViewModel ForEdit(IOpenSystem openSystem, BuildUnitDto buildUnit, IDialogService dialogs)
  {
    return new BuildUnitDialogViewModel(openSystem, buildUnit.ComponentId, buildUnit, dialogs, DialogText.EditBuildUnitTitle);
  }

  /// <inheritdoc />
  protected override void Accept()
  {
    ItemId id = ItemId.Parse(IdText);
    string? optionalDescription = OptionalText(Description);
    CodePath? codePath = CodePathOf(openSystem, CodePath.Text);

    if (editedBuildUnitId is null)
    {
      openSystem.AddBuildUnit(componentId, id, Name, optionalDescription, codePath);
      AddedId = id;
      return;
    }

    openSystem.EditBuildUnit(componentId, editedBuildUnitId, id, Name, optionalDescription, codePath);
  }

  /// <summary>
  /// Turns the code path field's text into a code path, or null when it's blank.
  /// </summary>
  /// <exception cref="DomainRuleException">The path can't be a code path.</exception>
  internal static CodePath? CodePathOf(IOpenSystem openSystem, string text)
  {
    string? optionalText = OptionalText(text);
    if (optionalText is null)
    {
      return null;
    }

    return openSystem.CodePathFor(optionalText);
  }
}
