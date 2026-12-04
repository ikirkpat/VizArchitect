using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Asks for a package group's new ID and name. Its description and packages stay as they are.
/// </summary>
public class RenamePackageGroupDialogViewModel : RenameDialogViewModel
{
  private readonly IOpenSystem openSystem;
  private readonly ItemId currentId;
  private readonly string? description;

  /// <summary>
  /// Creates the dialog for a package group, filled in with its ID and name.
  /// </summary>
  public RenamePackageGroupDialogViewModel(IOpenSystem openSystem, PackageGroupDto group)
    : base(DialogText.RenamePackageGroupTitle, group.Id.Value, group.Name)
  {
    this.openSystem = openSystem;
    currentId = group.Id;
    description = group.Description;
  }

  /// <inheritdoc />
  protected override void Accept()
  {
    ItemId id = ItemId.Parse(IdText);
    openSystem.EditPackageGroup(currentId, id, Name, description);
  }
}
