using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Asks which system to open a plan file with, when no system is open or the plan names another:
/// the open system (if there is one), the system the plan names, shown by its path, or another
/// system file the user picks. Opening with the plan's system isn't offered when it isn't found.
/// </summary>
public partial class PlanSystemDialogViewModel : ObservableObject
{
  private readonly IDialogService dialogs;

  /// <summary>The system file to open the plan with, or null until one is chosen; the dialog closes once it's set.</summary>
  [ObservableProperty]
  private string? chosen;

  /// <summary>Whether the user chose the open system; the dialog closes once it's set.</summary>
  [ObservableProperty]
  private bool isOpenSystemChosen;

  /// <summary>
  /// Creates the dialog for a plan file.
  /// </summary>
  /// <param name="planFile">What the plan file says about itself.</param>
  /// <param name="openSystemName">The open system's name, or null with no system open.</param>
  /// <param name="dialogs">Asks for another system file.</param>
  public PlanSystemDialogViewModel(PlanFileDto planFile, string? openSystemName, IDialogService dialogs)
  {
    this.dialogs = dialogs;
    PlanTitle = planFile.Title;
    SystemFilePath = planFile.SystemFilePath;
    IsSystemFileFound = planFile.IsSystemFileFound;
    OpenSystemName = openSystemName;
  }

  /// <summary>
  /// The plan's title.
  /// </summary>
  public string PlanTitle { get; }

  /// <summary>
  /// The full path of the system file the plan names.
  /// </summary>
  public string SystemFilePath { get; }

  /// <summary>
  /// Whether the system file the plan names is there.
  /// </summary>
  public bool IsSystemFileFound { get; }

  /// <summary>
  /// The open system's name, or null with no system open.
  /// </summary>
  public string? OpenSystemName { get; }

  /// <summary>
  /// Whether a system is open, so the plan can be opened over it.
  /// </summary>
  public bool HasOpenSystem => OpenSystemName is not null;

  /// <summary>
  /// The text of the button that opens the plan over the open system.
  /// </summary>
  public string UseOpenSystemText => string.Format(DialogText.UseOpenSystemButtonFormat, OpenSystemName);

  /// <summary>
  /// Whether the label above the path says the plan was made from another system than the open one.
  /// </summary>
  public bool IsFromAnotherSystem => HasOpenSystem && IsSystemFileFound;

  /// <summary>
  /// Whether the label above the path says the plan was made from the system at that path, with no
  /// system open.
  /// </summary>
  public bool IsFromFoundSystem => !HasOpenSystem && IsSystemFileFound;

  // Use {open system}: the plan opens over the open system.
  [RelayCommand(CanExecute = nameof(HasOpenSystem))]
  private void UseOpenSystem()
  {
    IsOpenSystemChosen = true;
  }

  // Open with This System: the system the plan names.
  [RelayCommand(CanExecute = nameof(IsSystemFileFound))]
  private void UsePlansSystem()
  {
    Chosen = SystemFilePath;
  }

  // Choose Another System…: backing out of the picker leaves the dialog open.
  [RelayCommand]
  private async Task ChooseAnother()
  {
    string? picked = await dialogs.PickSystemFileToOpen();
    if (picked is null)
    {
      return;
    }

    Chosen = picked;
  }
}
