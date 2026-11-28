using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Asks for an external system's ID, name and description, to add one or edit one.
/// </summary>
public class ExternalSystemDialogViewModel : ItemDetailsDialogViewModel
{
  private readonly IOpenSystem openSystem;
  private readonly ItemId? editedId;

  private ExternalSystemDialogViewModel(
    IOpenSystem openSystem,
    ExternalSystemDto? edited,
    string title)
    : base(
      title,
      edited?.Id.Value ?? string.Empty,
      edited?.Name ?? string.Empty,
      edited?.Description)
  {
    this.openSystem = openSystem;
    editedId = edited?.Id;
  }

  /// <summary>
  /// The ID of the external system added, once an Add dialog's OK has added it; otherwise null.
  /// </summary>
  public ItemId? AddedId { get; private set; }

  /// <summary>
  /// A dialog that adds a new external system.
  /// </summary>
  public static ExternalSystemDialogViewModel ForAdd(IOpenSystem openSystem)
  {
    return new ExternalSystemDialogViewModel(openSystem, null, DialogText.AddExternalSystemTitle);
  }

  /// <summary>
  /// A dialog that edits an external system, filled in with what it has now.
  /// </summary>
  public static ExternalSystemDialogViewModel ForEdit(IOpenSystem openSystem, ExternalSystemDto externalSystem)
  {
    return new ExternalSystemDialogViewModel(openSystem, externalSystem, DialogText.EditExternalSystemTitle);
  }

  /// <inheritdoc />
  protected override void Accept()
  {
    ItemId id = ItemId.Parse(IdText);
    string? optionalDescription = OptionalText(Description);

    if (editedId is null)
    {
      openSystem.AddExternalSystem(id, Name, optionalDescription);
      AddedId = id;
      return;
    }

    openSystem.EditExternalSystem(editedId, id, Name, optionalDescription);
  }
}
