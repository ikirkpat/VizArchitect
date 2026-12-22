using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Edits the open system's ID, name and description, and where its code artifacts are saved: on
/// this machine only, in a folder here, or in the system's files.
/// </summary>
public partial class SystemDetailsDialogViewModel : ItemDetailsDialogViewModel
{
  private readonly IOpenSystem openSystem;
  private readonly IDialogService dialogs;
  private readonly SystemDto shown;

  [ObservableProperty]
  [NotifyPropertyChangedFor(nameof(IsSystemFiles))]
  [NotifyPropertyChangedFor(nameof(ShowsFolder))]
  private bool isMachineOnly;

  [ObservableProperty]
  private string artifactsFolder;

  /// <summary>
  /// Creates the dialog, filled in with the system as it is now. The folder starts as this
  /// machine's folder for the system, or the one it would get, so the user only ever changes it.
  /// </summary>
  public SystemDetailsDialogViewModel(IOpenSystem openSystem, IDialogService dialogs)
    : base(
      DialogText.SystemDetailsTitle,
      openSystem.Current.Id.Value,
      openSystem.Current.Name,
      openSystem.Current.Description)
  {
    this.openSystem = openSystem;
    this.dialogs = dialogs;
    shown = openSystem.Current;
    isMachineOnly = shown.CodeArtifacts == CodeArtifactsStorage.Machine;
    artifactsFolder = shown.CodeArtifactsFolder ?? shown.ProposedCodeArtifactsFolder ?? string.Empty;
  }

  /// <summary>
  /// Whether code artifacts are saved in the system's files: the other choice.
  /// </summary>
  public bool IsSystemFiles
  {
    get => !IsMachineOnly;
    set => IsMachineOnly = !value;
  }

  /// <summary>
  /// Whether the folder field shows: only for This machine only.
  /// </summary>
  public bool ShowsFolder => IsMachineOnly;

  private CodeArtifactsStorage Storage => IsMachineOnly ? CodeArtifactsStorage.Machine : CodeArtifactsStorage.SystemFiles;

  private string? MachineFolder => IsMachineOnly ? OptionalText(ArtifactsFolder)?.Trim() : null;

  /// <inheritdoc />
  protected override async Task<bool> IsReadyToAccept()
  {
    // Accept refuses a folder that isn't a full path, with the reason.
    string? folder = MachineFolder;
    if (folder is null || folder == shown.CodeArtifactsFolder || !Path.IsPathFullyQualified(folder))
    {
      return true;
    }

    CodeArtifactsFolderCheckDto check = await openSystem.CodeArtifactsFolderHolds(folder);
    if (!check.HasData)
    {
      return true;
    }

    string question = check.SavedForSystem is null
      ? string.Format(DialogText.CodeArtifactsFolderInUseFormat, folder)
      : string.Format(DialogText.CodeArtifactsFolderInUseForSystemFormat, folder, check.SavedForSystem.Value);
    return await dialogs.Confirm(DialogText.CodeArtifactsFolderInUseTitle, question, DialogText.CodeArtifactsFolderInUseConfirm);
  }

  /// <inheritdoc />
  protected override void Accept()
  {
    CodeArtifactsStorage storage = Storage;
    string? machineFolder = MachineFolder;

    // Checked before anything is applied, so a refusal leaves the system as it was.
    if (IsMachineOnly && !Path.IsPathFullyQualified(machineFolder ?? string.Empty))
    {
      throw new DomainRuleException(DialogText.CodeArtifactsFolderNeeded);
    }

    ItemId id = ItemId.Parse(IdText);
    string? optionalDescription = OptionalText(Description);
    bool detailsChanged = id != shown.Id || Name != shown.Name || optionalDescription != shown.Description;
    if (detailsChanged)
    {
      openSystem.EditSystemDetails(id, Name, optionalDescription);
    }

    bool placeChanged = storage != shown.CodeArtifacts || machineFolder != shown.CodeArtifactsFolder;
    if (placeChanged)
    {
      openSystem.SetCodeArtifactsPlace(storage, machineFolder);
    }
  }

  [RelayCommand]
  private async Task BrowseFolder()
  {
    string? startFolder = OptionalText(ArtifactsFolder);
    string? folderPath = await dialogs.PickCodeArtifactsFolder(startFolder);
    if (folderPath is null)
    {
      return;
    }

    ArtifactsFolder = folderPath;
  }
}
