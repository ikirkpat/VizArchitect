using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Asks which system to open a plan file with, when no system is open: the system the plan names,
/// shown by its path, or another system file the user picks. Only picking is offered when the
/// plan's system isn't found.
/// </summary>
public partial class PlanSystemDialogViewModel : ObservableObject
{
  private readonly IDialogService dialogs;

  /// <summary>The system file to open the plan with, or null until one is chosen; the dialog closes once it's set.</summary>
  [ObservableProperty]
  private string? chosen;

  /// <summary>
  /// Creates the dialog for a plan file.
  /// </summary>
  /// <param name="planFile">What the plan file says about itself.</param>
  /// <param name="dialogs">Asks for another system file.</param>
  public PlanSystemDialogViewModel(PlanFileDto planFile, IDialogService dialogs)
  {
    this.dialogs = dialogs;
    PlanTitle = planFile.Title;
    SystemFilePath = planFile.SystemFilePath;
    IsSystemFileFound = planFile.IsSystemFileFound;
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
