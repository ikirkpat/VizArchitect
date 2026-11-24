using CommunityToolkit.Mvvm.ComponentModel;
using VizArchitect.Core.Editing;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// File → New system: asks for the new system's ID, name and description.
/// </summary>
public partial class NewSystemDialogViewModel : RuleCheckedDialogViewModel
{
  private readonly SystemSessions sessions;

  [ObservableProperty]
  private string idText = string.Empty;

  [ObservableProperty]
  private string name = string.Empty;

  [ObservableProperty]
  private string? description;

  /// <summary>
  /// Creates the dialog.
  /// </summary>
  public NewSystemDialogViewModel(SystemSessions sessions)
  {
    this.sessions = sessions;
  }

  /// <summary>
  /// The new system, once the dialog has been confirmed.
  /// </summary>
  public OpenSystem? CreatedSystem { get; private set; }

  /// <inheritdoc />
  protected override void Accept()
  {
    string? optionalDescription = OptionalText(Description);
    CreatedSystem = sessions.CreateNew(IdText, Name, optionalDescription);
  }
}
