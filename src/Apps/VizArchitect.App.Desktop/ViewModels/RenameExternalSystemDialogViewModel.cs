using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Asks for an external system's new ID and name. Its description stays as it is.
/// </summary>
public class RenameExternalSystemDialogViewModel : RenameDialogViewModel
{
  private readonly IOpenSystem openSystem;
  private readonly ItemId currentId;
  private readonly string? description;

  /// <summary>
  /// Creates the dialog for an external system, filled in with its ID and name.
  /// </summary>
  public RenameExternalSystemDialogViewModel(IOpenSystem openSystem, ExternalSystemDto externalSystem)
    : base(DialogText.RenameExternalSystemTitle, externalSystem.Id.Value, externalSystem.Name)
  {
    this.openSystem = openSystem;
    currentId = externalSystem.Id;
    description = externalSystem.Description;
  }

  /// <inheritdoc />
  protected override void Accept()
  {
    ItemId id = ItemId.Parse(IdText);
    openSystem.EditExternalSystem(currentId, id, Name, description);
  }
}
