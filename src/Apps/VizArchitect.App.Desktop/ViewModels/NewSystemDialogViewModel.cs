using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// File → New system: asks for the new system's ID, name and description.
/// </summary>
public class NewSystemDialogViewModel : ItemDetailsDialogViewModel
{
  private readonly ISystemSessions sessions;

  /// <summary>
  /// Creates the dialog with empty fields.
  /// </summary>
  public NewSystemDialogViewModel(ISystemSessions sessions)
    : base(DialogText.NewSystemTitle, string.Empty, string.Empty, null)
  {
    this.sessions = sessions;
  }

  /// <summary>
  /// The new system, once the dialog has been confirmed.
  /// </summary>
  public IOpenSystem? CreatedSystem { get; private set; }

  /// <inheritdoc />
  protected override void Accept()
  {
    string? optionalDescription = OptionalText(Description);
    CreatedSystem = sessions.CreateNew(IdText, Name, optionalDescription);
  }
}
