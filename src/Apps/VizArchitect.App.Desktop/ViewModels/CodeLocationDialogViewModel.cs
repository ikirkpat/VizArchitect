using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Settings;
using VizArchitect.Core.Systems;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Sets where the system's code is, and where that's kept: on this machine only, or shared with
/// the system. When the system has both, it also picks which one is used. It only collects the
/// choices; the caller applies them once the dialog is confirmed.
/// </summary>
public partial class CodeLocationDialogViewModel : RuleCheckedDialogViewModel
{
  private readonly IDialogService dialogs;

  [ObservableProperty]
  private string codePath = string.Empty;

  [ObservableProperty]
  private bool isShared;

  [ObservableProperty]
  private bool isUsingShared;

  /// <summary>
  /// Creates the dialog for the open system.
  /// </summary>
  public CodeLocationDialogViewModel(OpenSystem openSystem, IDialogService dialogs)
  {
    this.dialogs = dialogs;

    MachineCodeLocation? machine = openSystem.MachineCodeLocation;
    string? sharedPath = openSystem.System.SharedCodeLocation;
    CanShare = openSystem.FolderPath is not null;
    HasBoth = machine?.Path is not null && sharedPath is not null;
    CurrentCodeLocation = openSystem.CodeLocation;
    isUsingShared = machine?.PickedSource == CodeLocationSource.Shared;
  }

  /// <summary>
  /// Whether the code location can be shared: only once the system has a folder.
  /// </summary>
  public bool CanShare { get; }

  /// <summary>
  /// Whether the system has both code locations, so the user can pick which is used.
  /// </summary>
  public bool HasBoth { get; }

  /// <summary>
  /// The code location in use now, or null.
  /// </summary>
  public string? CurrentCodeLocation { get; }

  /// <summary>
  /// The new code location's path, or null if the user only switched which one is used.
  /// </summary>
  public string? NewCodePath => OptionalText(CodePath);

  /// <inheritdoc />
  protected override void Accept()
  {
    if (IsShared && !CanShare)
    {
      throw new DomainRuleException(OpenSystem.SaveBeforeSharingReason);
    }

    if (NewCodePath is null && !HasBoth)
    {
      throw new DomainRuleException(DialogText.ChooseCodeLocation);
    }
  }

  [RelayCommand]
  private async Task Browse()
  {
    string? folderPath = await dialogs.PickCodeFolder();
    if (folderPath is null)
    {
      return;
    }

    CodePath = folderPath;
  }
}
