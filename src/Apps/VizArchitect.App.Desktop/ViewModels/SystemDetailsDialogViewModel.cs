using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Edits the open system's ID, name and description.
/// </summary>
public class SystemDetailsDialogViewModel : ItemDetailsDialogViewModel
{
  private readonly IOpenSystem openSystem;

  /// <summary>
  /// Creates the dialog, filled in with the system's details as they are now.
  /// </summary>
  public SystemDetailsDialogViewModel(IOpenSystem openSystem)
    : base(
      DialogText.SystemDetailsTitle,
      openSystem.Current.Id.Value,
      openSystem.Current.Name,
      openSystem.Current.Description)
  {
    this.openSystem = openSystem;
  }

  /// <inheritdoc />
  protected override void Accept()
  {
    ItemId id = ItemId.Parse(IdText);
    string? optionalDescription = OptionalText(Description);

    openSystem.EditSystemDetails(id, Name, optionalDescription);
  }
}
