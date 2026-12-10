using System.Globalization;
using VizArchitect.App.Desktop.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Launching;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The main window: its title, the File and Edit menus' commands, and the map of the open system.
/// </summary>
public partial class MainWindowViewModel : ObservableObject
{
  private readonly ISystemSessions sessions;
  private readonly IDialogService dialogs;
  private readonly IToastService? toasts;
  private readonly IBackgroundRunner backgroundRunner;
  private readonly CodeEditorPicker codeEditorPicker;
  private readonly CodeEditorOpener codeEditorOpener;
  private readonly UnsavedWorkGuard unsavedWorkGuard;
  private readonly string? startupFile;
  private string? waitingHandOver;

  /// <summary>Whether a system is being opened, which shows the opening overlay.</summary>
  [ObservableProperty]
  private bool isOpening;

  /// <summary>What the opening overlay says: "Opening {system name}…".</summary>
  [ObservableProperty]
  private string openingText = string.Empty;

  [ObservableProperty]
  [NotifyPropertyChangedFor(nameof(Title))]
  [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
  [NotifyCanExecuteChangedFor(nameof(SavePlanAsCommand))]
  [NotifyCanExecuteChangedFor(nameof(FitToViewCommand))]
  [NotifyCanExecuteChangedFor(nameof(ResetLayoutCommand))]
  [NotifyCanExecuteChangedFor(nameof(EditSystemCodeLocationCommand))]
  [NotifyCanExecuteChangedFor(nameof(GroupByFolderCommand))]
  [NotifyCanExecuteChangedFor(nameof(RefreshAllCodeCommand))]
  [NotifyCanExecuteChangedFor(nameof(ShowPlatformLibrariesCommand))]
  [NotifyPropertyChangedFor(nameof(IsShowingPlatformLibraries))]
  [NotifyCanExecuteChangedFor(nameof(ShowExternalPackagesCommand))]
  [NotifyPropertyChangedFor(nameof(IsShowingExternalPackages))]
  [NotifyCanExecuteChangedFor(nameof(ShowOtherBuildUnitsCommand))]
  [NotifyCanExecuteChangedFor(nameof(FindCommand))]
  [NotifyCanExecuteChangedFor(nameof(LayOutTopToBottomCommand))]
  [NotifyCanExecuteChangedFor(nameof(LayOutLeftToRightCommand))]
  [NotifyPropertyChangedFor(nameof(IsLayingOutTopToBottom))]
  [NotifyPropertyChangedFor(nameof(IsLayingOutLeftToRight))]
  [NotifyPropertyChangedFor(nameof(IsShowingOtherBuildUnits))]
  [NotifyPropertyChangedFor(nameof(IsGroupedByFolder))]
  [NotifyPropertyChangedFor(nameof(IsReadOnly))]
  [NotifyPropertyChangedFor(nameof(LockBannerText))]
  [NotifyPropertyChangedFor(nameof(IsTakeOverShown))]
  [NotifyCanExecuteChangedFor(nameof(TakeOverCommand))]
  [NotifyCanExecuteChangedFor(nameof(NewPlanCommand))]
  [NotifyCanExecuteChangedFor(nameof(EditPlanCommand))]
  [NotifyCanExecuteChangedFor(nameof(DeletePlanCommand))]
  [NotifyCanExecuteChangedFor(nameof(OpenPlanCommand))]
  [NotifyCanExecuteChangedFor(nameof(ClosePlanCommand))]
  [NotifyPropertyChangedFor(nameof(IsPlanOpen))]
  [NotifyPropertyChangedFor(nameof(IsDiffsOnly))]
  [NotifyCanExecuteChangedFor(nameof(ToggleDiffsOnlyCommand))]
  private SystemMapViewModel? map;

  /// <summary>
  /// Creates the main window's view model with no system open.
  /// </summary>
  /// <param name="sessions">Starts and opens systems.</param>
  /// <param name="dialogs">Shows dialogs, pickers and messages.</param>
  /// <param name="machineSettings">This machine's settings, such as the code editor picked.</param>
  /// <param name="codeEditorLauncher">Starts the code editor for Open in Editor.</param>
  /// <param name="backgroundRunner">Runs the map's slow work off the UI thread.</param>
  /// <param name="startupFile">
  /// The system or plan file the app was started with, opened by <see cref="OpenStartupFile"/>,
  /// or null to start with no system open.
  /// </param>
  /// <param name="toasts">Confirms each change with a toast; null shows none.</param>
  /// <param name="runningApp">Hands over plan files from later launches; null takes none.</param>
  public MainWindowViewModel(
    ISystemSessions sessions,
    IDialogService dialogs,
    IMachineSettings machineSettings,
    ICodeEditorLauncher codeEditorLauncher,
    IBackgroundRunner backgroundRunner,
    string? startupFile = null,
    IToastService? toasts = null,
    IRunningApp? runningApp = null)
  {
    this.toasts = toasts;
    this.backgroundRunner = backgroundRunner;
    this.sessions = sessions;
    this.dialogs = dialogs;
    this.startupFile = startupFile;
    codeEditorPicker = new CodeEditorPicker(machineSettings, dialogs);
    codeEditorOpener = new CodeEditorOpener(machineSettings, codeEditorLauncher, codeEditorPicker, dialogs);
    unsavedWorkGuard = new UnsavedWorkGuard(dialogs, SaveOpenSystem);
    if (runningApp is not null)
    {
      runningApp.FileHandedOver += OnFileHandedOver;
    }
  }

  /// <summary>
  /// Raised when the window should close. Unsaved work has already been dealt with.
  /// </summary>
  public event EventHandler? CloseRequested;

  /// <summary>
  /// Raised when a later launch hands over a plan file, so the window comes to the front.
  /// </summary>
  public event EventHandler? BringToFrontRequested;

  /// <summary>
  /// The opening of the plan file a later launch last handed over; done once it's open, or once
  /// it's waiting for the system being opened or the code being generated.
  /// </summary>
  public Task HandedOverWork { get; private set; } = Task.CompletedTask;

  /// <summary>
  /// The window title: the open system's name, then the open plan's title if a plan is open,
  /// marked while there's unsaved work.
  /// </summary>
  public string Title
  {
    get
    {
      if (Map is null)
      {
        return WindowText.AppName;
      }

      IOpenSystem openSystem = Map.OpenSystem;
      string unsavedMark = openSystem.HasUnsavedChanges ? WindowText.UnsavedMark : string.Empty;
      string planPart = string.Empty;
      PlanDto? plan = CurrentPlan();
      if (plan is not null)
      {
        planPart = WindowText.TitleSeparator + plan.Title;
      }

      return unsavedMark + openSystem.Current.Name + planPart + WindowText.TitleSeparator + WindowText.AppName;
    }
  }

  /// <summary>
  /// Whether a plan is open, so the map shows the system as planned.
  /// </summary>
  public bool IsPlanOpen => CurrentPlan() is not null;

  /// <summary>
  /// Whether the open system can only be looked at: another app holds its edit lock, so every
  /// command that would change it is off.
  /// </summary>
  public bool IsReadOnly => Map?.IsReadOnly == true;

  /// <summary>
  /// The banner across the top while read only: which app holds the edit lock, and since when.
  /// Null while the system can be edited.
  /// </summary>
  public string? LockBannerText
  {
    get
    {
      EditLockDto? editLock = Map?.OpenSystem.EditLock;
      if (!IsReadOnly || editLock is null)
      {
        return null;
      }

      string holderName = WindowText.CommandLineAppName;
      if (editLock.Holder == EditLockHolder.Desktop)
      {
        holderName = WindowText.DesktopAppName;
      }

      DateTimeOffset since = editLock.Since.ToLocalTime();
      return string.Format(CultureInfo.CurrentCulture, WindowText.ReadOnlyBannerFormat, holderName, since);
    }
  }

  /// <summary>
  /// Whether the banner offers Take Over: the edit lock is held by a command-line session.
  /// </summary>
  public bool IsTakeOverShown => IsReadOnly && Map?.OpenSystem.EditLock?.CanTakeOver == true;

  /// <summary>
  /// Whether build units' code is grouped by folder rather than by namespace: View → Group Code by
  /// Folder is checked.
  /// </summary>
  public bool IsGroupedByFolder => Map?.OpenSystem.Current.CodeGrouping == CodeGrouping.Folder;

  /// <summary>
  /// Whether the platform's own libraries are shown: View → Show Platform Libraries is checked.
  /// </summary>
  public bool IsShowingPlatformLibraries => Map?.ShowsPlatformLibraries == true;

  /// <summary>
  /// Whether external packages are shown: View → Show External Packages is checked.
  /// </summary>
  public bool IsShowingExternalPackages => Map?.ShowsExternalPackages == true;

  /// <summary>
  /// Whether a build unit's code levels show other build units and the links to and from them:
  /// View → Show Other Build Units is checked.
  /// </summary>
  public bool IsShowingOtherBuildUnits => Map?.ShowsOtherBuildUnits == true;

  /// <summary>
  /// Whether every level hides the boxes outside the open plan's diffs: View → Diffs Only is checked.
  /// </summary>
  public bool IsDiffsOnly => Map?.IsDiffsOnly == true;

  /// <summary>Whether boxes are laid out top to bottom: View → Layout → Top to Bottom is checked.</summary>
  public bool IsLayingOutTopToBottom => Map?.LayoutOrientation == LayoutOrientation.TopToBottom;

  /// <summary>Whether boxes are laid out left to right: View → Layout → Left to Right is checked.</summary>
  public bool IsLayingOutLeftToRight => Map?.LayoutOrientation == LayoutOrientation.LeftToRight;

  /// <summary>
  /// Whether the window can close now: asks about unsaved work first, if there is any.
  /// </summary>
  public Task<bool> ConfirmClose() => unsavedWorkGuard.ConfirmLeave(Map?.OpenSystem);

  /// <summary>
  /// Closes the open system as the window closes, letting go of its edit lock. Unsaved work has
  /// already been dealt with.
  /// </summary>
  public void CloseOpenSystem() => Map?.OpenSystem.Close();

  // Take Over ends the agent's session after asking, so this app can edit.
  [RelayCommand(CanExecute = nameof(IsTakeOverShown))]
  private async Task TakeOver()
  {
    bool isConfirmed = await dialogs.Confirm(
      DialogText.TakeOverTitle,
      DialogText.TakeOverQuestion,
      DialogText.TakeOverConfirm);

    if (!isConfirmed)
    {
      return;
    }

    try
    {
      IOpenSystem openSystem = Map!.OpenSystem;
      await Map!.Activity.WriteInBackground(openSystem.TakeOverEditLock);
    }
    catch (Exception exception) when (exception is DomainRuleException or IOException or UnauthorizedAccessException)
    {
      await dialogs.ShowError(exception.Message);
    }
  }

  [RelayCommand(CanExecute = nameof(IsNotGenerating))]
  private async Task NewSystem()
  {
    bool canLeave = await unsavedWorkGuard.ConfirmLeave(Map?.OpenSystem);
    if (!canLeave)
    {
      return;
    }

    NewSystemDialogViewModel dialog = new NewSystemDialogViewModel(sessions);
    bool isConfirmed = await dialogs.ShowDialog(dialog);
    if (!isConfirmed || dialog.CreatedSystem is null)
    {
      return;
    }

    Show(dialog.CreatedSystem);
  }

  [RelayCommand(CanExecute = nameof(CanEditOpenSystem))]
  private async Task EditSystemCodeLocation()
  {
    await Map!.SetCodeLocationCommand.ExecuteAsync(null);
  }

  // Edit → Code Editor…: this machine's setting, not the system's, so it works with no system
  // open and while the system is read only.
  [RelayCommand]
  private Task PickCodeEditor() => codeEditorPicker.Pick();

  [RelayCommand(CanExecute = nameof(IsNotGenerating))]
  private async Task OpenSystem()
  {
    bool canLeave = await unsavedWorkGuard.ConfirmLeave(Map?.OpenSystem);
    if (!canLeave)
    {
      return;
    }

    string? systemFilePath = await dialogs.PickSystemFileToOpen();
    if (systemFilePath is null)
    {
      return;
    }

    await OpenSystemFile(systemFilePath);
  }

  /// <summary>
  /// Opens the file the app was started with, if it was given one: a system file as File → Open
  /// system would, or a plan file's system with that plan open. A file that can't be opened is
  /// shown as an error, and no system is open.
  /// </summary>
  public async Task OpenStartupFile()
  {
    if (startupFile is null)
    {
      return;
    }

    if (IsPlanFile(startupFile))
    {
      await OpenPlanFile(startupFile);
      return;
    }

    await OpenSystemFile(startupFile);
  }

  private static bool IsPlanFile(string filePath)
  {
    string extension = Path.GetExtension(filePath);
    return extension.Equals(PlanFileFormat.Extension, StringComparison.OrdinalIgnoreCase);
  }

  // With no system open, asks which system to open a plan file with (the one it names, or
  // another), opens that system, then the plan.
  private async Task OpenPlanFile(string planFilePath)
  {
    PlanFileDto planFile;
    try
    {
      planFile = await sessions.PlanFileOf(planFilePath);
    }
    catch (Exception exception) when (exception is SystemFolderException or IOException or UnauthorizedAccessException)
    {
      await dialogs.ShowError(exception.Message);
      return;
    }

    PlanSystemDialogViewModel dialog = new PlanSystemDialogViewModel(planFile, dialogs);
    bool isConfirmed = await dialogs.ShowDialog(dialog);
    if (!isConfirmed || dialog.Chosen is null)
    {
      return;
    }

    bool isOpen = await OpenSystemFile(dialog.Chosen);
    if (!isOpen)
    {
      return;
    }

    await OpenPlanShowingErrors(() => Map!.OpenSystem.OpenPlanFile(planFilePath));
  }

  // A plan file from a later launch: opened against the open system, after the usual question about
  // unsaved work, or with no system open, as a plan file opens at startup. While a system is
  // opening or code is generating, it waits until that's done.
  private void OnFileHandedOver(object? sender, string planFilePath)
  {
    BringToFrontRequested?.Invoke(this, EventArgs.Empty);
    if (IsOpening || Map?.IsGenerating == true)
    {
      waitingHandOver = planFilePath;
      return;
    }

    HandedOverWork = OpenHandedOverFile(planFilePath);
  }

  private async Task OpenHandedOverFile(string planFilePath)
  {
    if (Map is null)
    {
      await OpenPlanFile(planFilePath);
      return;
    }

    bool canSwitch = await ConfirmSwitchPlan();
    if (!canSwitch)
    {
      return;
    }

    await OpenPlanShowingErrors(() => Map.OpenSystem.OpenPlanFile(planFilePath));
  }

  // Opens the plan file a later launch handed over while the app was busy.
  private void OpenWaitingHandOver()
  {
    if (waitingHandOver is not string planFilePath || IsOpening || Map?.IsGenerating == true)
    {
      return;
    }

    waitingHandOver = null;
    HandedOverWork = OpenHandedOverFile(planFilePath);
  }

  partial void OnIsOpeningChanged(bool value) => OpenWaitingHandOver();

  // Shows "Opening {name}…" while the system is read, with the name read from its file first. A
  // file that can't be read fails there, before the overlay shows.
  // Says whether the system is now shown.
  private async Task<bool> OpenSystemFile(string systemFilePath)
  {
    IOpenSystem openSystem;
    try
    {
      string systemName = await sessions.SystemNameIn(systemFilePath);
      OpeningText = string.Format(WindowText.OpeningSystemFormat, systemName);
      IsOpening = true;
      openSystem = await sessions.Open(systemFilePath, null);
    }
    catch (Exception exception) when (exception is SystemFolderException or IOException or UnauthorizedAccessException)
    {
      IsOpening = false;
      await dialogs.ShowError(exception.Message);
      return false;
    }

    Show(openSystem);
    IsOpening = false;
    return true;
  }

  /// <summary>
  /// Saves the open system, asking where its folder goes if it has never been saved. Problems are
  /// shown to the user, and the unsaved work is kept.
  /// </summary>
  /// <returns>True if the save finished; false if it failed or the user backed out.</returns>
  public async Task<bool> SaveOpenSystem()
  {
    IOpenSystem openSystem = Map!.OpenSystem;
    string? folderPath = await FolderToSaveIn(openSystem);
    if (folderPath is null)
    {
      return false;
    }

    try
    {
      await openSystem.Save(folderPath);
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
      await dialogs.ShowError(WindowText.SaveFailedPrefix + exception.Message);
      return false;
    }

    return true;
  }

  [RelayCommand(CanExecute = nameof(CanSave))]
  private async Task Save()
  {
    await SaveOpenSystem();
  }

  // File → Save As… (Command+Alt+S): saves everything, with the open plan written to a file the
  // user picks. The plan's old file stays as it was last saved.
  [RelayCommand(CanExecute = nameof(CanEditOpenPlan))]
  private async Task SavePlanAs()
  {
    IOpenSystem openSystem = Map!.OpenSystem;
    PlanDto plan = CurrentPlan()!;
    string? folderPath = await FolderToSaveIn(openSystem);
    if (folderPath is null)
    {
      return;
    }

    string suggestedName = Path.GetFileName(plan.FilePath) ?? plan.Ref.PlansFolderFileName!;
    string? startFolder = Path.GetDirectoryName(plan.FilePath);
    string? planFilePath = await dialogs.PickPlanFileToSave(suggestedName, startFolder);
    if (planFilePath is null)
    {
      return;
    }

    try
    {
      await openSystem.SavePlanAs(planFilePath, folderPath);
    }
    catch (DomainRuleException exception)
    {
      await dialogs.ShowError(exception.Message);
    }
    catch (Exception exception) when (exception is SystemFolderException or IOException or UnauthorizedAccessException)
    {
      await dialogs.ShowError(WindowText.SaveFailedPrefix + exception.Message);
    }
  }

  [RelayCommand(CanExecute = nameof(HasOpenSystem))]
  private void FitToView() => Map!.Level.RequestFitToView();

  // Resetting moves back every box the user placed by hand, so it asks first.
  [RelayCommand(CanExecute = nameof(HasOpenSystem))]
  private async Task ResetLayout()
  {
    bool isConfirmed = await dialogs.Confirm(
      DialogText.ResetLayoutTitle,
      DialogText.ResetLayoutQuestion,
      DialogText.ResetLayoutConfirm);

    if (!isConfirmed)
    {
      return;
    }

    Map!.Level.RequestResetLayout();
  }

  // Edit → Refresh All Code.
  [RelayCommand(CanExecute = nameof(CanEditOpenSystem))]
  private async Task RefreshAllCode()
  {
    await Map!.RefreshAllCodeCommand.ExecuteAsync(null);
  }

  // View → Group Code by Folder switches the grouping, as unsaved work saved with the system.
  [RelayCommand(CanExecute = nameof(CanEditOpenSystem))]
  private async Task GroupByFolder()
  {
    CodeGrouping grouping = IsGroupedByFolder ? CodeGrouping.Namespace : CodeGrouping.Folder;
    IOpenSystem openSystem = Map!.OpenSystem;
    await Map!.Activity.WriteInBackground(() => openSystem.SetCodeGrouping(grouping));
  }

  // View → Show Platform Libraries: screen state only, never saved.
  [RelayCommand(CanExecute = nameof(HasOpenSystem))]
  private void ShowPlatformLibraries()
  {
    Map!.ShowsPlatformLibraries = !Map.ShowsPlatformLibraries;
    OnPropertyChanged(nameof(IsShowingPlatformLibraries));
  }

  // View → Show External Packages: screen state only, never saved.
  [RelayCommand(CanExecute = nameof(HasOpenSystem))]
  private void ShowExternalPackages()
  {
    Map!.ShowsExternalPackages = !Map.ShowsExternalPackages;
    OnPropertyChanged(nameof(IsShowingExternalPackages));
  }

  // View → Find (Ctrl+F): searches from the level shown, then jumps to the item picked.
  [RelayCommand(CanExecute = nameof(HasOpenSystem))]
  private async Task Find()
  {
    FindDialogViewModel dialog = new FindDialogViewModel(Map!.OpenSystem, Map.Level.FindScope);
    bool isPicked = await dialogs.ShowDialog(dialog);
    if (!isPicked || dialog.Picked is null)
    {
      return;
    }

    Map.JumpTo(dialog.Picked);
  }

  // View → Layout → Top to Bottom: screen state only, never saved.
  [RelayCommand(CanExecute = nameof(HasOpenSystem))]
  private Task LayOutTopToBottom() => LayOut(LayoutOrientation.TopToBottom);

  // View → Layout → Left to Right: screen state only, never saved.
  [RelayCommand(CanExecute = nameof(HasOpenSystem))]
  private Task LayOutLeftToRight() => LayOut(LayoutOrientation.LeftToRight);

  // Changing which way boxes are laid out lays every level out again, so it asks first, like
  // Reset Layout. The menu's checks are refreshed either way, since clicking one moves its check.
  private async Task LayOut(LayoutOrientation orientation)
  {
    if (Map!.LayoutOrientation == orientation)
    {
      RefreshLayoutChecks();
      return;
    }

    bool isConfirmed = await dialogs.Confirm(
      DialogText.ChangeLayoutTitle,
      DialogText.ChangeLayoutQuestion,
      DialogText.ChangeLayoutConfirm);

    if (isConfirmed)
    {
      Map.LayoutOrientation = orientation;
    }

    RefreshLayoutChecks();
  }

  private void RefreshLayoutChecks()
  {
    OnPropertyChanged(nameof(IsLayingOutTopToBottom));
    OnPropertyChanged(nameof(IsLayingOutLeftToRight));
  }

  // View → Show Other Build Units: screen state only, never saved.
  [RelayCommand(CanExecute = nameof(HasOpenSystem))]
  private void ShowOtherBuildUnits()
  {
    Map!.ShowsOtherBuildUnits = !Map.ShowsOtherBuildUnits;
    OnPropertyChanged(nameof(IsShowingOtherBuildUnits));
  }

  // View → Diffs Only: screen state only, never saved. The item shows only while a plan is open.
  [RelayCommand(CanExecute = nameof(HasOpenSystem))]
  private void ToggleDiffsOnly() => Map!.ToggleDiffsOnly();

  [RelayCommand(CanExecute = nameof(CanEditOpenSystem))]
  private async Task NewPlan()
  {
    bool canSwitch = await ConfirmSwitchPlan();
    if (!canSwitch)
    {
      return;
    }

    PlanDialogViewModel dialog = PlanDialogViewModel.ForNew(Map!.OpenSystem, dialogs);
    dialog.Activity = Map!.Activity;
    await dialogs.ShowDialog(dialog);
  }

  [RelayCommand(CanExecute = nameof(CanEditOpenPlan))]
  private async Task EditPlan()
  {
    PlanDto plan = CurrentPlan()!;
    PlanDialogViewModel dialog = PlanDialogViewModel.ForEdit(Map!.OpenSystem, plan);
    dialog.Activity = Map!.Activity;
    await dialogs.ShowDialog(dialog);
  }

  // Deleting reaches the folder straight away: the plan's unsaved changes go with it, so there's
  // nothing to ask about first. A system never saved keeps it as unsaved work.
  [RelayCommand(CanExecute = nameof(CanEditOpenPlan))]
  private async Task DeletePlan()
  {
    IOpenSystem openSystem = Map!.OpenSystem;
    PlanDto plan = CurrentPlan()!;
    string question = string.Format(DialogText.DeletePlanQuestionFormat, plan.Title);
    bool isConfirmed = await dialogs.Confirm(DialogText.DeletePlanTitle, question, DialogText.DeletePlanConfirm);
    if (!isConfirmed)
    {
      return;
    }

    try
    {
      await Map!.Activity.WriteInBackground(() => openSystem.DeletePlan(plan.Ref));
    }
    catch (DomainRuleException exception)
    {
      await dialogs.ShowError(exception.Message);
      return;
    }

    if (openSystem.FolderPath is not null)
    {
      await SaveOpenSystem();
    }
  }

  // Opening or closing a plan only changes what's shown, so it works while read only.
  [RelayCommand(CanExecute = nameof(CanOpenAPlan))]
  private async Task OpenPlan()
  {
    IOpenSystem openSystem = Map!.OpenSystem;
    OpenPlanDialogViewModel dialog = new OpenPlanDialogViewModel(openSystem.Plans, dialogs, openSystem.FolderPath);
    bool isConfirmed = await dialogs.ShowDialog(dialog);
    if (!isConfirmed || (dialog.Picked is null && dialog.PickedFile is null))
    {
      return;
    }

    bool canSwitch = await ConfirmSwitchPlan();
    if (!canSwitch)
    {
      return;
    }

    await OpenPlanShowingErrors(() => OpenPickedPlan(openSystem, Map!.Activity, dialog));
  }

  // Opens a plan, from the list or a file, against the open system. A plan Core refuses, or a file
  // that can't be read, is shown as an error, and what was open stays open.
  private async Task OpenPlanShowingErrors(Func<Task> open)
  {
    try
    {
      await open();
    }
    catch (Exception exception) when (exception is DomainRuleException or SystemFolderException or IOException or UnauthorizedAccessException)
    {
      await dialogs.ShowError(exception.Message);
    }
  }

  // A plan file picked with Browse… opens against the open system, wherever it is. A plan from
  // the list opens in the background.
  private static Task OpenPickedPlan(IOpenSystem openSystem, MapActivity activity, OpenPlanDialogViewModel dialog)
  {
    if (dialog.PickedFile is not null)
    {
      return openSystem.OpenPlanFile(dialog.PickedFile);
    }

    PlanRef plan = dialog.Picked!.Ref;
    return activity.WriteInBackground(() => openSystem.OpenPlan(plan));
  }

  [RelayCommand(CanExecute = nameof(CanClosePlan))]
  private async Task ClosePlan()
  {
    bool canSwitch = await ConfirmSwitchPlan();
    if (!canSwitch)
    {
      return;
    }

    IOpenSystem openSystem = Map!.OpenSystem;
    await Map!.Activity.WriteInBackground(openSystem.ClosePlan);
  }

  // Unsaved work belongs to the plan, or actual state, it was made in: it's saved or dropped
  // before switching. A folder that can't be read again for Discard is shown, and nothing switches.
  private async Task<bool> ConfirmSwitchPlan()
  {
    try
    {
      return await unsavedWorkGuard.ConfirmSwitchPlan(Map!.OpenSystem, Map!.Activity);
    }
    catch (Exception exception) when (exception is SystemFolderException or IOException or UnauthorizedAccessException)
    {
      await dialogs.ShowError(exception.Message);
      return false;
    }
  }

  private PlanDto? CurrentPlan()
  {
    IOpenSystem? openSystem = Map?.OpenSystem;
    if (openSystem?.OpenPlanRef is null)
    {
      return null;
    }

    return openSystem.Plans.FirstOrDefault(plan => plan.Ref == openSystem.OpenPlanRef);
  }

  private bool CanOpenAPlan() => Map is not null && !Map.IsGenerating;

  private bool CanClosePlan() => Map is not null && !Map.IsGenerating && CurrentPlan() is not null;

  private bool CanEditOpenPlan() => CanEditOpenSystem() && CurrentPlan() is not null;

  private bool HasOpenSystem() => Map is not null;

  private bool CanSave() => Map?.OpenSystem.HasUnsavedChanges == true && !Map.IsGenerating;

  private bool CanEditOpenSystem() => Map is not null && !Map.IsGenerating && !IsReadOnly;

  // While code is generating the system can't change under the run, or be left.
  private bool IsNotGenerating() => Map?.IsGenerating != true;

  // The system's folder, or for a system never saved, a usable folder the user picks. Null if
  // the user backed out.
  private async Task<string?> FolderToSaveIn(IOpenSystem openSystem)
  {
    if (openSystem.FolderPath is not null)
    {
      return openSystem.FolderPath;
    }

    return await PickUsableFolder();
  }

  private async Task<string?> PickUsableFolder()
  {
    while (true)
    {
      string? folderPath = await dialogs.PickFolderToSave();
      if (folderPath is null)
      {
        return null;
      }

      FolderCheckDto check = sessions.CheckFolder(folderPath);
      if (check.IsUsable)
      {
        return folderPath;
      }

      await dialogs.ShowError(check.Reason!);
    }
  }

  [RelayCommand]
  private async Task Exit()
  {
    bool canClose = await ConfirmClose();
    if (!canClose)
    {
      return;
    }

    CloseRequested?.Invoke(this, EventArgs.Empty);
  }

  private void Show(IOpenSystem openSystem)
  {
    if (Map is not null)
    {
      Map.OpenSystem.Changed -= OnOpenSystemChanged;
      Map.OpenSystem.FolderChanged -= OnFolderChanged;
      Map.PropertyChanged -= OnMapPropertyChanged;
      Map.Close();
      Map.OpenSystem.Close();
    }

    openSystem.Changed += OnOpenSystemChanged;
    openSystem.FolderChanged += OnFolderChanged;
    Map = new SystemMapViewModel(openSystem, dialogs, codeEditorOpener.Open, backgroundRunner);
    Map.PropertyChanged += OnMapPropertyChanged;
  }

  private void OnMapPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
  {
    // The map turns Diffs Only on and off, from the menu or when the plan closes.
    if (args.PropertyName == nameof(SystemMapViewModel.IsDiffsOnly))
    {
      OnPropertyChanged(nameof(IsDiffsOnly));
      return;
    }

    if (args.PropertyName != nameof(SystemMapViewModel.IsGenerating))
    {
      return;
    }

    OpenWaitingHandOver();
    SaveCommand.NotifyCanExecuteChanged();
    SavePlanAsCommand.NotifyCanExecuteChanged();
    EditSystemCodeLocationCommand.NotifyCanExecuteChanged();
    GroupByFolderCommand.NotifyCanExecuteChanged();
    RefreshAllCodeCommand.NotifyCanExecuteChanged();
    NewPlanCommand.NotifyCanExecuteChanged();
    EditPlanCommand.NotifyCanExecuteChanged();
    DeletePlanCommand.NotifyCanExecuteChanged();
    OpenPlanCommand.NotifyCanExecuteChanged();
    ClosePlanCommand.NotifyCanExecuteChanged();
    NewSystemCommand.NotifyCanExecuteChanged();
    OpenSystemCommand.NotifyCanExecuteChanged();
  }

  // Another app saved the system and it was read again: say so, since the map just changed by
  // itself.
  private void OnFolderChanged(object? sender, EventArgs args) => toasts?.Show(ToastWording.ReloadedText);

  private void OnOpenSystemChanged(object? sender, OpenSystemChangedEventArgs args)
  {
    if (args.Summary is ChangeSummaryDto summary)
    {
      toasts?.Show(ToastWording.TextOf(summary));
    }

    OnPropertyChanged(nameof(Title));
    OnPropertyChanged(nameof(IsPlanOpen));
    OnPropertyChanged(nameof(IsGroupedByFolder));
    OnPropertyChanged(nameof(IsReadOnly));
    OnPropertyChanged(nameof(LockBannerText));
    OnPropertyChanged(nameof(IsTakeOverShown));
    SaveCommand.NotifyCanExecuteChanged();
    SavePlanAsCommand.NotifyCanExecuteChanged();
    EditSystemCodeLocationCommand.NotifyCanExecuteChanged();
    GroupByFolderCommand.NotifyCanExecuteChanged();
    RefreshAllCodeCommand.NotifyCanExecuteChanged();
    TakeOverCommand.NotifyCanExecuteChanged();
    NewPlanCommand.NotifyCanExecuteChanged();
    EditPlanCommand.NotifyCanExecuteChanged();
    DeletePlanCommand.NotifyCanExecuteChanged();
    OpenPlanCommand.NotifyCanExecuteChanged();
    ClosePlanCommand.NotifyCanExecuteChanged();
  }
}
