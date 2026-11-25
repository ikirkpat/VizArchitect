using CommunityToolkit.Mvvm.ComponentModel;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Systems;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Asks for a component's new ID and name. Its description stays as it is.
/// </summary>
public partial class RenameComponentDialogViewModel : RuleCheckedDialogViewModel
{
  private readonly OpenSystem openSystem;
  private readonly ItemId currentId;
  private readonly string? description;

  [ObservableProperty]
  private string idText;

  [ObservableProperty]
  private string name;

  /// <summary>
  /// Creates the dialog for a component, filled in with its ID and name.
  /// </summary>
  public RenameComponentDialogViewModel(OpenSystem openSystem, Component component)
  {
    this.openSystem = openSystem;
    currentId = component.Id;
    description = component.Description;
    idText = component.Id.Value;
    name = component.Name;
  }

  /// <summary>
  /// The dialog's title.
  /// </summary>
  public string Title => DialogText.RenameComponentTitle;

  /// <inheritdoc />
  protected override void Accept()
  {
    ItemId id = ItemId.Parse(IdText);
    EditComponentChange change = new EditComponentChange(currentId, id, Name, description);
    openSystem.Apply(change);
  }
}
