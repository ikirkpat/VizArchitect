using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Sets where the system's code is, and where that's kept: on this machine only, or shared with
/// the system. When the system has both, it also picks which one is used. It only collects the
/// choices; the caller applies them once the dialog is confirmed.
/// </summary>
public partial class CodeLocationDialogViewModel : RuleCheckedDialogViewModel
{
  private readonly IDialogService dialogs;
  private readonly string? cannotShareReason;

  [ObservableProperty]
  private string codePath = string.Empty;

  [ObservableProperty]
  private bool isShared;

  [ObservableProperty]
  private bool isUsingShared;

  /// <summary>
  /// Creates the dialog for the open system.
  /// </summary>
  public CodeLocationDialogViewModel(IOpenSystem openSystem, IDialogService dialogs)
  {
    this.dialogs = dialogs;

    CodeLocationsDto codeLocations = openSystem.CodeLocations;
    cannotShareReason = codeLocations.CannotShareReason;
    CanShare = cannotShareReason is null;
    HasBoth = codeLocations.MachinePath is not null && codeLocations.SharedPath is not null;
    CurrentCodeLocation = openSystem.CodeLocation;
    isUsingShared = codeLocations.PickedSource == CodeLocationSource.Shared;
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
      throw new DomainRuleException(cannotShareReason!);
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
