using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Edit → Code Artifacts on This Machine…: lists every code artifacts folder this machine keeps,
/// and deletes the ones the user picks right away. It has nothing to confirm; closing it changes
/// nothing more.
/// </summary>
public partial class CodeArtifactsDialogViewModel : ObservableObject
{
  private readonly IMachineSettings machineSettings;
  private readonly IOpenSystem? openSystem;
  private readonly IDialogService dialogs;

  /// <summary>
  /// Creates the dialog. <see cref="Load"/> fills it in.
  /// </summary>
  /// <param name="machineSettings">Lists and deletes this machine's folders.</param>
  /// <param name="openSystem">The system open in this app, or null.</param>
  /// <param name="dialogs">Asks before deleting, and shows problems.</param>
  public CodeArtifactsDialogViewModel(IMachineSettings machineSettings, IOpenSystem? openSystem, IDialogService dialogs)
  {
    this.machineSettings = machineSettings;
    this.openSystem = openSystem;
    this.dialogs = dialogs;
  }

  /// <summary>
  /// Every folder this machine keeps.
  /// </summary>
  public ObservableCollection<CodeArtifactsEntryViewModel> Entries { get; } = new ObservableCollection<CodeArtifactsEntryViewModel>();

  /// <summary>
  /// Whether this machine keeps no code artifacts folder.
  /// </summary>
  public bool IsEmpty => Entries.Count == 0;

  /// <summary>
  /// Reads this machine's folders into <see cref="Entries"/>.
  /// </summary>
  /// <exception cref="IOException">This machine's list of folders can't be read.</exception>
  public async Task Load()
  {
    IReadOnlyList<CodeArtifactsFolderDto> folders = await machineSettings.CodeArtifactsFolders();

    Entries.Clear();
    foreach (CodeArtifactsFolderDto folder in folders)
    {
      bool isOpenSystem = IsOpen(folder.SystemFile);
      CodeArtifactsEntryViewModel entry = new CodeArtifactsEntryViewModel(folder, isOpenSystem);
      Entries.Add(entry);
    }

    OnPropertyChanged(nameof(IsEmpty));
  }

  [RelayCommand]
  private async Task Delete(CodeArtifactsEntryViewModel entry)
  {
    if (entry.IsOpenSystem && openSystem!.HasUnsavedChanges)
    {
      await dialogs.ShowError(DialogText.SaveBeforeDeletingCodeArtifacts);
      return;
    }

    string question = string.Format(DialogText.DeleteCodeArtifactsQuestionFormat, entry.Folder, entry.SystemFile);
    bool isConfirmed = await dialogs.Confirm(DialogText.DeleteCodeArtifactsTitle, question, DialogText.DeleteCodeArtifactsConfirm);
    if (!isConfirmed)
    {
      return;
    }

    try
    {
      await DeleteCodeArtifactsOf(entry);
    }
    catch (Exception exception) when (exception is SystemFolderException or DomainRuleException or IOException or UnauthorizedAccessException)
    {
      await dialogs.ShowError(exception.Message);
      return;
    }

    Entries.Remove(entry);
    OnPropertyChanged(nameof(IsEmpty));
  }

  // The open system deletes its own, so the map shows them gone. A folder left over from before
  // the open system's code artifacts went into its files isn't what it shows, so it goes like any
  // other.
  private Task DeleteCodeArtifactsOf(CodeArtifactsEntryViewModel entry)
  {
    bool isShown = entry.IsOpenSystem && openSystem!.Current.CodeArtifacts == CodeArtifactsStorage.Machine;
    return isShown ? openSystem!.DeleteMachineCodeArtifacts() : machineSettings.DeleteCodeArtifacts(entry.SystemFile);
  }

  private bool IsOpen(string systemFile)
  {
    string? openFolder = openSystem?.FolderPath;
    string? systemFolder = Path.GetDirectoryName(systemFile);
    if (openFolder is null || systemFolder is null)
    {
      return false;
    }

    return Path.GetFullPath(systemFolder) == Path.GetFullPath(openFolder);
  }
}
