using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.Core.Editing;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// A build unit's code path field: the text the user types, and Browse buttons for a file or a
/// folder that start in the system's code location. Used by the dialogs that set a code path.
/// </summary>
public partial class CodePathFieldViewModel : ObservableObject
{
  private readonly IDialogService dialogs;
  private readonly string? codeLocation;

  [ObservableProperty]
  private string text;

  /// <summary>
  /// Creates the field for the open system.
  /// </summary>
  /// <param name="openSystem">The system whose code location the code path is inside.</param>
  /// <param name="dialogs">Shows the file and folder pickers.</param>
  /// <param name="currentCodePath">The code path shown at first, or null for none.</param>
  public CodePathFieldViewModel(OpenSystem openSystem, IDialogService dialogs, string? currentCodePath)
  {
    this.dialogs = dialogs;
    codeLocation = openSystem.CodeLocation;
    text = currentCodePath ?? string.Empty;
  }

  /// <summary>
  /// Whether the Browse buttons work: only once the system has a code location.
  /// </summary>
  public bool CanBrowse => codeLocation is not null;

  [RelayCommand(CanExecute = nameof(CanBrowse))]
  private async Task BrowseFile()
  {
    string? filePath = await dialogs.PickBuildUnitFile(codeLocation);
    if (filePath is null)
    {
      return;
    }

    Text = filePath;
  }

  [RelayCommand(CanExecute = nameof(CanBrowse))]
  private async Task BrowseFolder()
  {
    string? folderPath = await dialogs.PickBuildUnitFolder(codeLocation);
    if (folderPath is null)
    {
      return;
    }

    Text = folderPath;
  }
}
