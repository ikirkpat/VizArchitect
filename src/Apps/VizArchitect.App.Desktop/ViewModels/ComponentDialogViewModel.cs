using CommunityToolkit.Mvvm.ComponentModel;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Systems;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Asks for a component's ID, name and description, to add a component or edit one.
/// </summary>
public partial class ComponentDialogViewModel : RuleCheckedDialogViewModel
{
  private readonly OpenSystem openSystem;
  private readonly ItemId? editedComponentId;

  [ObservableProperty]
  private string idText;

  [ObservableProperty]
  private string name;

  [ObservableProperty]
  private string? description;

  private ComponentDialogViewModel(OpenSystem openSystem, Component? editedComponent, string title)
  {
    this.openSystem = openSystem;
    editedComponentId = editedComponent?.Id;
    idText = editedComponent?.Id.Value ?? string.Empty;
    name = editedComponent?.Name ?? string.Empty;
    description = editedComponent?.Description;
    Title = title;
  }

  /// <summary>
  /// The dialog's title.
  /// </summary>
  public string Title { get; }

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
