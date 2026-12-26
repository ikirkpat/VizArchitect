using VizArchitect.App.Desktop.Text;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Dialogs;

/// <summary>
/// Shows real windows: the OS file and folder pickers and the app's own dialogs, owned by the main window.
/// </summary>
public sealed class AvaloniaDialogService : IDialogService
{
  private readonly Func<Window> getOwner;

  /// <summary>
  /// Creates the service. Dialogs are owned by the window <paramref name="getOwner"/> returns.
  /// </summary>
  public AvaloniaDialogService(Func<Window> getOwner)
  {
    this.getOwner = getOwner;
  }

  /// <inheritdoc />
  public Task<string?> PickFolderToSave() => PickFolder(DialogText.PickFolderToSaveTitle, null);

  /// <inheritdoc />
  public async Task<string?> PickSystemFileToOpen()
  {
    IStorageProvider storage = getOwner().StorageProvider;
    FilePickerOpenOptions options = new FilePickerOpenOptions
    {
      Title = DialogText.PickSystemFileToOpenTitle,
      AllowMultiple = false,
      FileTypeFilter = new[] { SystemFileType() },
    };

    IReadOnlyList<IStorageFile> files = await storage.OpenFilePickerAsync(options);
    if (files.Count == 0)
    {
      return null;
    }

    return files[0].TryGetLocalPath();
  }

  /// <inheritdoc />
  public async Task<string?> PickSystemOrPlanFileToOpen()
  {
    IStorageProvider storage = getOwner().StorageProvider;
    FilePickerOpenOptions options = new FilePickerOpenOptions
    {
      Title = DialogText.PickSystemOrPlanFileToOpenTitle,
      AllowMultiple = false,
      FileTypeFilter = new[] { SystemOrPlanFileType(), SystemFileType(), PlanFileType() },
    };

    IReadOnlyList<IStorageFile> files = await storage.OpenFilePickerAsync(options);
    if (files.Count == 0)
    {
      return null;
    }

    return files[0].TryGetLocalPath();
  }

  /// <inheritdoc />
  public async Task<string?> PickPlanFileToSave(string suggestedName, string? startFolder)
  {
    IStorageProvider storage = getOwner().StorageProvider;
    IStorageFolder? startLocation = await StartLocation(storage, startFolder);
    FilePickerSaveOptions options = new FilePickerSaveOptions
    {
      Title = DialogText.PickPlanFileToSaveTitle,
      SuggestedFileName = suggestedName,
      SuggestedStartLocation = startLocation,
      DefaultExtension = PlanFileFormat.Extension,
      FileTypeChoices = new[] { PlanFileType() },
      ShowOverwritePrompt = true,
    };

    IStorageFile? file = await storage.SaveFilePickerAsync(options);
    return file?.TryGetLocalPath();
  }

  /// <inheritdoc />
  public async Task<string?> PickPlanFileToOpen(string? startFolder)
  {
    IStorageProvider storage = getOwner().StorageProvider;
    IStorageFolder? startLocation = await StartLocation(storage, startFolder);
    FilePickerOpenOptions options = new FilePickerOpenOptions
    {
      Title = DialogText.PickPlanFileToOpenTitle,
      AllowMultiple = false,
      SuggestedStartLocation = startLocation,
      FileTypeFilter = new[] { PlanFileType() },
    };

    IReadOnlyList<IStorageFile> files = await storage.OpenFilePickerAsync(options);
    if (files.Count == 0)
    {
      return null;
    }

    return files[0].TryGetLocalPath();
  }

  /// <inheritdoc />
  public Task<string?> PickCodeFolder() => PickFolder(DialogText.PickCodeFolderTitle, null);

  /// <inheritdoc />
  public async Task<string?> PickBuildUnitFile(string? startFolder)
  {
    IStorageProvider storage = getOwner().StorageProvider;
    IStorageFolder? startLocation = await StartLocation(storage, startFolder);
    FilePickerOpenOptions options = new FilePickerOpenOptions
    {
      Title = DialogText.PickBuildUnitFileTitle,
      AllowMultiple = false,
      SuggestedStartLocation = startLocation,
    };

    IReadOnlyList<IStorageFile> files = await storage.OpenFilePickerAsync(options);
    if (files.Count == 0)
    {
      return null;
    }

    return files[0].TryGetLocalPath();
  }

  /// <inheritdoc />
  public Task<string?> PickBuildUnitFolder(string? startFolder)
  {
    return PickFolder(DialogText.PickBuildUnitFolderTitle, startFolder);
  }

  /// <inheritdoc />
  public Task<string?> PickCodeArtifactsFolder(string? startFolder)
  {
    return PickFolder(DialogText.PickCodeArtifactsFolderTitle, startFolder);
  }

  /// <inheritdoc />
  public async Task<UnsavedChoice> AskUnsaved(bool canDiscard)
  {
    UnsavedChangesDialog dialog = new UnsavedChangesDialog(canDiscard);
    UnsavedChoice? choice = await dialog.ShowDialog<UnsavedChoice?>(getOwner());
    return choice ?? UnsavedChoice.Cancel;
  }

  /// <inheritdoc />
  public Task<CodeArtifactsCarryOver?> AskCodeArtifactsCarryOver(CodeArtifactsCarryOverQuestion question)
  {
    CodeArtifactsCarryOverDialog dialog = new CodeArtifactsCarryOverDialog(question);
    return dialog.ShowDialog<CodeArtifactsCarryOver?>(getOwner());
  }

  /// <inheritdoc />
  public async Task<bool> Confirm(string title, string question, string confirmText)
  {
    ConfirmDialog dialog = new ConfirmDialog(title, question, confirmText);
    bool? isConfirmed = await dialog.ShowDialog<bool?>(getOwner());
    return isConfirmed == true;
  }

  /// <inheritdoc />
  public Task ShowError(string message)
  {
    MessageDialog dialog = new MessageDialog(message);
    return dialog.ShowDialog(getOwner());
  }

  /// <inheritdoc />
  public Task ShowInfo(string title, string message)
  {
    MessageDialog dialog = new MessageDialog(message);
    dialog.Title = title;
    return dialog.ShowDialog(getOwner());
  }

  /// <inheritdoc />
  public async Task<string?> AskComment()
  {
    CommentDialogViewModel dialog = new CommentDialogViewModel();
    CommentDialog window = new CommentDialog(dialog);
    bool? isConfirmed = await window.ShowDialog<bool?>(getOwner());
    return isConfirmed == true ? dialog.Text : null;
  }

  /// <inheritdoc />
  public async Task<bool> ShowDialog(object dialogViewModel)
  {
    Window dialog = CreateDialogFor(dialogViewModel);
    bool? isConfirmed = await dialog.ShowDialog<bool?>(getOwner());
    return isConfirmed == true;
  }

  private static Window CreateDialogFor(object dialogViewModel)
  {
    // Checked before ItemDetailsDialogViewModel, which they derive from.
    if (dialogViewModel is BuildUnitDialogViewModel buildUnitDialog)
    {
      return new BuildUnitDialog(buildUnitDialog);
    }

    if (dialogViewModel is RegionDialogViewModel regionDialog)
    {
      return new RegionDialog(regionDialog);
    }

    if (dialogViewModel is RegionColorDialogViewModel regionColorDialog)
    {
      return new RegionColorDialog(regionColorDialog);
    }

    if (dialogViewModel is SystemDetailsDialogViewModel systemDetailsDialog)
    {
      return new SystemDetailsDialog(systemDetailsDialog);
    }

    if (dialogViewModel is ItemDetailsDialogViewModel itemDetailsDialog)
    {
      return new ItemDetailsDialog(itemDetailsDialog);
    }

    if (dialogViewModel is PlanDialogViewModel planDialog)
    {
      return new PlanDialog(planDialog);
    }

    if (dialogViewModel is OpenPlanDialogViewModel openPlanDialog)
    {
      return new OpenPlanDialog(openPlanDialog);
    }

    if (dialogViewModel is PlanSystemDialogViewModel planSystemDialog)
    {
      return new PlanSystemDialog(planSystemDialog);
    }

    if (dialogViewModel is CodeLocationDialogViewModel codeLocationDialog)
    {
      return new CodeLocationDialog(codeLocationDialog);
    }

    if (dialogViewModel is RenameDialogViewModel renameDialog)
    {
      return new RenameDialog(renameDialog);
    }

    if (dialogViewModel is CodePathDialogViewModel codePathDialog)
    {
      return new CodePathDialog(codePathDialog);
    }

    if (dialogViewModel is ShowHiddenDialogViewModel showHiddenDialog)
    {
      return new ShowHiddenDialog(showHiddenDialog);
    }

    if (dialogViewModel is FindDialogViewModel findDialog)
    {
      return new FindDialog(findDialog);
    }

    if (dialogViewModel is MoveToComponentDialogViewModel moveToComponentDialog)
    {
      return new MoveToComponentDialog(moveToComponentDialog);
    }

    if (dialogViewModel is MoveToRegionDialogViewModel moveToRegionDialog)
    {
      return new MoveToRegionDialog(moveToRegionDialog);
    }

    if (dialogViewModel is CodeEditorDialogViewModel codeEditorDialog)
    {
      return new CodeEditorDialog(codeEditorDialog);
    }

    if (dialogViewModel is CodeArtifactsDialogViewModel codeArtifactsDialog)
    {
      return new CodeArtifactsDialog(codeArtifactsDialog);
    }

    throw new ArgumentException($"No dialog is set up for {dialogViewModel.GetType().Name}.", nameof(dialogViewModel));
  }

  private static async Task<IStorageFolder?> StartLocation(IStorageProvider storage, string? startFolder)
  {
    if (startFolder is null)
    {
      return null;
    }

    return await storage.TryGetFolderFromPathAsync(startFolder);
  }

  private async Task<string?> PickFolder(string title, string? startFolder)
  {
    IStorageProvider storage = getOwner().StorageProvider;
    IStorageFolder? startLocation = await StartLocation(storage, startFolder);
    FolderPickerOpenOptions options = new FolderPickerOpenOptions
    {
      Title = title,
      AllowMultiple = false,
      SuggestedStartLocation = startLocation,
    };

    IReadOnlyList<IStorageFolder> folders = await storage.OpenFolderPickerAsync(options);
    if (folders.Count == 0)
    {
      return null;
    }

    return folders[0].TryGetLocalPath();
  }

  private static FilePickerFileType SystemFileType()
  {
    string systemFilePattern = "*" + SystemFileFormat.Extension;
    return new FilePickerFileType(DialogText.SystemFileTypeName)
    {
      Patterns = new[] { systemFilePattern },
    };
  }

  private static FilePickerFileType SystemOrPlanFileType()
  {
    string systemFilePattern = "*" + SystemFileFormat.Extension;
    string planFilePattern = "*" + PlanFileFormat.Extension;
    return new FilePickerFileType(DialogText.SystemOrPlanFileTypeName)
    {
      Patterns = new[] { systemFilePattern, planFilePattern },
    };
  }

  private static FilePickerFileType PlanFileType()
  {
    string planFilePattern = "*" + PlanFileFormat.Extension;
    return new FilePickerFileType(DialogText.PlanFileTypeName)
    {
      Patterns = new[] { planFilePattern },
    };
  }
}
