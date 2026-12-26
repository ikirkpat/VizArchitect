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
/// What every window of the app shares: the open system, the File and Edit menus' commands, the
/// window title, the read-only banner, and the windows themselves. Each window's own state (its
/// map and View menu) is in its <see cref="MainWindowViewModel"/>.
/// </summary>
public partial class AppSessionViewModel : ObservableObject
{
  private readonly ISystemSessions sessions;
  private readonly IDialogService dialogs;
  private readonly IToastService? toasts;
  private readonly IBackgroundRunner backgroundRunner;
  private readonly ChangeListModeMemory changeListModes;
  private readonly IMachineSettings machineSettings;
  private readonly CodeEditorPicker codeEditorPicker;
  private readonly CodeEditorOpener codeEditorOpener;
  private readonly UnsavedWorkGuard unsavedWorkGuard;
  private readonly string? startupFile;
  private readonly Func<MainWindowViewModel, IDialogService> dialogsForWindow;
  private readonly Func<MainWindowViewModel, IToastService?> toastsForWindow;
  private readonly Dictionary<MainWindowViewModel, IToastService?> windowToasts = new Dictionary<MainWindowViewModel, IToastService?>();
  private MainWindowViewModel? lastWriter;
  private MainWindowViewModel? activeWindow;
  private SharedCodeCut? codeCut;
  private readonly List<MainWindowViewModel> windows = new List<MainWindowViewModel>();
  private string? waitingHandOver;

  /// <summary>Whether a system is being opened, which shows the opening overlay.</summary>
  [ObservableProperty]
  private bool isOpening;

  /// <summary>What the opening overlay says: "Opening {system name}…".</summary>
  [ObservableProperty]
  private string openingText = string.Empty;

  /// <summary>
  /// Creates the app's session with no system open, and its primary window.
  /// </summary>
  /// <param name="sessions">Starts and opens systems.</param>
  /// <param name="dialogs">Shows dialogs, pickers and messages, owned by the primary window.</param>
  /// <param name="machineSettings">This machine's settings, such as the code editor picked.</param>
  /// <param name="codeEditorLauncher">Starts the code editor for Open in Editor.</param>
  /// <param name="backgroundRunner">Runs the map's slow work off the UI thread.</param>
  /// <param name="startupFile">
  /// The system or plan file the app was started with, opened by <see cref="OpenStartupFile"/>,
  /// or null to start with no system open.
  /// </param>
  /// <param name="toasts">Confirms each change with a toast; null shows none.</param>
  /// <param name="runningApp">Hands over plan files from later launches; null takes none.</param>
  /// <param name="dialogsForWindow">
  /// Makes the dialog service of a window opened after the primary, owned by that window; null
  /// shows them all through <paramref name="dialogs"/>.
  /// </param>
  /// <param name="toastsForWindow">
  /// Makes the toast service of a window opened after the primary, shown in that window; null
  /// shows its toasts through <paramref name="toasts"/>.
  /// </param>
  public AppSessionViewModel(
    ISystemSessions sessions,
    IDialogService dialogs,
    IMachineSettings machineSettings,
    ICodeEditorLauncher codeEditorLauncher,
    IBackgroundRunner backgroundRunner,
    string? startupFile = null,
    IToastService? toasts = null,
    IRunningApp? runningApp = null,
    Func<MainWindowViewModel, IDialogService>? dialogsForWindow = null,
    Func<MainWindowViewModel, IToastService?>? toastsForWindow = null)
  {
    this.dialogsForWindow = dialogsForWindow ?? (window => dialogs);
    this.toastsForWindow = toastsForWindow ?? (window => toasts);
    this.toasts = toasts;
    this.backgroundRunner = backgroundRunner;
    this.sessions = sessions;
    this.dialogs = dialogs;
    this.startupFile = startupFile;
    this.machineSettings = machineSettings;
    changeListModes = new ChangeListModeMemory(machineSettings, dialogs, backgroundRunner);
    codeEditorPicker = new CodeEditorPicker(machineSettings, dialogs);
    codeEditorOpener = new CodeEditorOpener(machineSettings, codeEditorLauncher, codeEditorPicker, dialogs);
    unsavedWorkGuard = new UnsavedWorkGuard(dialogs, SaveOpenSystem);
    Primary = new MainWindowViewModel(this, window => dialogs, true);
    windows.Add(Primary);
    windowToasts[Primary] = toasts;
    if (runningApp is not null)
    {
      runningApp.FileHandedOver += OnFileHandedOver;
    }
  }

  // The primary window's map, which the File and Edit commands work on.
  private SystemMapViewModel? Map => Primary.Map;

  /// <summary>
  /// The window the app opens with: the only one with the File and Edit menus.
  /// </summary>
  public MainWindowViewModel Primary { get; }

  /// <summary>
  /// Every window open, the primary first.
  /// </summary>
  public IReadOnlyList<MainWindowViewModel> Windows => windows;

  /// <summary>
  /// Raised when a window opens after the primary, so the app shows it.
  /// </summary>
  public event EventHandler<WindowOpenedEventArgs>? WindowOpened;

  /// <summary>
  /// Raised when a window other than the primary closes, so the app closes it.
  /// </summary>
  public event EventHandler<MainWindowViewModel>? WindowClosed;

  /// <summary>
  /// Raised when the window should close. Unsaved work has already been dealt with.
  /// </summary>
  public event EventHandler? CloseRequested;

  /// <summary>
  /// Raised when a file is handed over to the running app, so the window comes to the front.
  /// </summary>
  public event EventHandler? BringToFrontRequested;

  /// <summary>
  /// The opening of the file last handed over (<see cref="OpenHandedOverFile"/>); done once it's
  /// open, or once it's waiting for the system being opened or the code being generated.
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

  // Edit → Code Artifacts on This Machine…: every system's folders here, not only the open one's,
  // so it works with no system open.
  [RelayCommand(CanExecute = nameof(IsNotGenerating))]
  private async Task ShowCodeArtifacts()
  {
    CodeArtifactsDialogViewModel dialog = new CodeArtifactsDialogViewModel(machineSettings, Map?.OpenSystem, dialogs);
    try
    {
      await dialog.Load();
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
      await dialogs.ShowError(exception.Message);
      return;
    }

    await dialogs.ShowDialog(dialog);
  }

  // File → Open…: a system file opens as a system, a plan file as a plan, and any other file is
  // refused. Unsaved work is asked about once the file is picked, since only then is it known
  // whether the app leaves the open system or only switches plans.
  [RelayCommand(CanExecute = nameof(IsNotGenerating))]
  private async Task OpenFile()
  {
    string? filePath = await dialogs.PickSystemOrPlanFileToOpen();
    if (filePath is null)
    {
      return;
    }

    await OpenSystemOrPlanFile(filePath);
  }

  // A system file opens as a system, a plan file as a plan, and any other file is refused.
  private async Task OpenSystemOrPlanFile(string filePath)
  {
    if (IsPlanFile(filePath))
    {
      await OpenPlanFile(filePath);
      return;
    }

    if (IsSystemFile(filePath))
    {
      await LeaveForSystemFile(filePath);
      return;
    }

    string fileName = Path.GetFileName(filePath);
    string problem = string.Format(DialogText.NotSystemOrPlanFileFormat, fileName);
    await dialogs.ShowError(problem);
  }

  // Asks about unsaved work, then opens the system file in place of the open system.
  private async Task LeaveForSystemFile(string systemFilePath)
  {
    bool canLeave = await unsavedWorkGuard.ConfirmLeave(Map?.OpenSystem);
    if (!canLeave)
    {
      return;
    }

    await OpenSystemFile(systemFilePath);
  }

  /// <summary>
  /// Reads the change list view mode last picked on this machine, then opens the file the app was
  /// started with, if it was given one: a system file as File → Open… would, or a plan file's
  /// system with that plan open. A file that can't be opened is shown as an error, and no system is
  /// open.
  /// </summary>
  public async Task OpenStartupFile()
  {
    await changeListModes.Load();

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

  private static bool IsSystemFile(string filePath)
  {
    string extension = Path.GetExtension(filePath);
    return extension.Equals(SystemFileFormat.Extension, StringComparison.OrdinalIgnoreCase);
  }

  // Opens a plan file from File → Open…, the start-up file or another launch. A plan file that
  // names the open system opens over it without asking; otherwise the user picks the system: the
  // open one (if any), the one the plan names, or another. A file that can't be read is shown, and
  // what was open stays open.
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

    if (Map is not null && Map.OpenSystem.IsSystemOf(planFile))
    {
      await OpenPlanOverOpenSystem(planFilePath);
      return;
    }

    string? openSystemName = Map?.OpenSystem.Current.Name;
    PlanSystemDialogViewModel dialog = new PlanSystemDialogViewModel(planFile, openSystemName, dialogs);
    bool isConfirmed = await dialogs.ShowDialog(dialog);
    if (!isConfirmed)
    {
      return;
    }

    if (dialog.IsOpenSystemChosen)
    {
      await OpenPlanOverOpenSystem(planFilePath);
      return;
    }

    if (dialog.Chosen is null)
    {
      return;
    }

    await OpenPlanWithSystem(planFilePath, dialog.Chosen);
  }

  // The plan joins the open system: only the open plan changes, so unsaved work is asked about as
  // for switching plans.
  private async Task OpenPlanOverOpenSystem(string planFilePath)
  {
    bool canSwitch = await ConfirmSwitchPlan();
    if (!canSwitch)
    {
      return;
    }

    await OpenPlanShowingErrors(() => Map!.OpenSystem.OpenPlanFile(planFilePath));
  }

  // The chosen system replaces the open one, after the question about unsaved work, and the plan
  // opens over it.
  private async Task OpenPlanWithSystem(string planFilePath, string systemFilePath)
  {
    bool canLeave = await unsavedWorkGuard.ConfirmLeave(Map?.OpenSystem);
    if (!canLeave)
    {
      return;
    }

    bool isOpen = await OpenSystemFile(systemFilePath);
    if (!isOpen)
    {
      return;
    }

    await OpenPlanShowingErrors(() => Map!.OpenSystem.OpenPlanFile(planFilePath));
  }

  /// <summary>
  /// Opens a file handed to the running app, by a later launch or by the operating system (macOS
  /// Finder sends the app the files it opens), as File → Open… opens a file: brings the window to
  /// the front, and waits while a system is opening or code is generating. The opening is
  /// <see cref="HandedOverWork"/>.
  /// </summary>
  /// <param name="filePath">The full path of the system or plan file.</param>
  public void OpenHandedOverFile(string filePath)
  {
    BringToFrontRequested?.Invoke(this, EventArgs.Empty);
    if (IsOpening || Map?.IsGenerating == true)
    {
      waitingHandOver = filePath;
      return;
    }

    HandedOverWork = OpenSystemOrPlanFile(filePath);
  }

  private void OnFileHandedOver(object? sender, string filePath) => OpenHandedOverFile(filePath);

  // Opens the file handed over while the app was busy.
  private void OpenWaitingHandOver()
  {
    if (waitingHandOver is not string filePath || IsOpening || Map?.IsGenerating == true)
    {
      return;
    }

    waitingHandOver = null;
    HandedOverWork = OpenSystemOrPlanFile(filePath);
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

    CodeArtifactsCarryOver? carryOver = await CodeArtifactsCarryOverFor(openSystem);
    if (carryOver is null)
    {
      return false;
    }

    try
    {
      await SaveWithBar(() => openSystem.Save(folderPath, carryOver.Value));
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
      await dialogs.ShowError(WindowText.SaveFailedPrefix + exception.Message);
      return false;
    }

    return true;
  }

  // Runs a save with the map busy and the loading bar on from the start, since most saves end
  // before the bar's delay does.
  private Task SaveWithBar(Func<Task> save)
  {
    MapActivity activity = Map!.Activity;
    return activity.Run(() =>
    {
      activity.ShowBar();
      return activity.WriteInBackground(save);
    });
  }

  // What the save does with code artifacts it moves away from a place that holds some: asks the
  // user, or Leave when nothing there needs a decision. Null when the user cancels the save.
  private async Task<CodeArtifactsCarryOver?> CodeArtifactsCarryOverFor(IOpenSystem openSystem)
  {
    CodeArtifactsMoveDto? move = await openSystem.PendingCodeArtifactsMove();
    if (move is null || !move.FromHasData)
    {
      return CodeArtifactsCarryOver.Leave;
    }

    string fromPlace = PlaceName(move.From, openSystem.FolderPath);
    string toPlace = PlaceName(move.To, openSystem.FolderPath);
    CodeArtifactsCarryOverQuestion question = new CodeArtifactsCarryOverQuestion(fromPlace, toPlace);
    return await dialogs.AskCodeArtifactsCarryOver(question);
  }

  // How a code artifacts question names a place: the system's files, or the folder's path.
  private static string PlaceName(string folder, string? systemFolder)
  {
    bool isSystemFolder = systemFolder is not null && Path.GetFullPath(folder) == Path.GetFullPath(systemFolder);
    return isSystemFolder ? DialogText.CodeArtifactsInSystemFiles : folder;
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
      await SaveWithBar(() => openSystem.SavePlanAs(planFilePath, folderPath));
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

  // Edit → Refresh All Code.
  [RelayCommand(CanExecute = nameof(CanEditOpenSystem))]
  private async Task RefreshAllCode()
  {
    await Map!.RefreshAllCodeCommand.ExecuteAsync(null);
  }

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
    await ConfirmExit();
  }

  /// <summary>
  /// Exits the app, as File → Exit or closing the primary window does: asks about unsaved work
  /// first, then closes every window and the system. Closes nothing when the architect cancels.
  /// </summary>
  public async Task ConfirmExit()
  {
    bool canClose = await ConfirmClose();
    if (!canClose)
    {
      return;
    }

    CloseRequested?.Invoke(this, EventArgs.Empty);
    CloseOpenSystem();
  }

  /// <summary>
  /// Closes a window other than the primary, never asking: the system stays open in the others.
  /// Does nothing for the primary, whose closing is the app's exit.
  /// </summary>
  public void CloseWindow(MainWindowViewModel window)
  {
    if (window.IsPrimary || !windows.Remove(window))
    {
      return;
    }

    window.Map?.Close();
    windowToasts.Remove(window);
    WindowClosed?.Invoke(this, window);
  }

  /// <summary>
  /// Opens a new window on the system open, with one tab on a place. The tab starts with a copy of
  /// the history of the tab shown in <paramref name="from"/>, and the window with a copy of its
  /// View choices and how each of its levels looks.
  /// </summary>
  /// <param name="from">The window it's opened from.</param>
  /// <param name="place">The place its tab shows.</param>
  /// <param name="arrival">What to do on the place once it shows, such as select a box.</param>
  public void OpenWindow(MainWindowViewModel from, MapPlace place, Action<MapLevelViewModel>? arrival = null)
  {
    MainWindowViewModel window = NewWindowFrom(from);
    window.Map!.StartFrom(from.Map!, place, arrival);
    Opened(window, from);
  }

  /// <summary>
  /// Moves a tab, with its history, to a new window of its own, as the tab menu's Split to New
  /// Window or dragging it off its bar does. The window starts with a copy of
  /// <paramref name="from"/>'s View choices and how its levels look. A window other than the
  /// primary left with no tabs closes. Returns null, changing nothing, for the primary window's
  /// last tab, which always stays.
  /// </summary>
  public MainWindowViewModel? SplitToNewWindow(MapTabViewModel tab, MainWindowViewModel from)
  {
    SystemMapViewModel source = from.Map!;
    if (!source.Tabs.CanTakeOut(tab))
    {
      return null;
    }

    MainWindowViewModel window = NewWindowFrom(from);
    SystemMapViewModel map = window.Map!;
    MapTabViewModel starting = map.Tabs.Active;
    map.TakeIn(source, tab, 0);
    map.Tabs.Close(starting);
    TakeOut(tab, from);
    Opened(window, from);
    return window;
  }

  /// <summary>
  /// Moves a tab, with its history, from one window's bar to another's, at a drop spot. It shows
  /// there with that window's View choices. A window other than the primary left with no tabs
  /// closes; the primary window's last tab never moves.
  /// </summary>
  /// <param name="tab">The tab dragged.</param>
  /// <param name="from">The window it's dragged from.</param>
  /// <param name="to">The window it's dropped on.</param>
  /// <param name="dropIndex">Where on that window's bar: 0 is before its first tab.</param>
  public void JoinTab(MapTabViewModel tab, MainWindowViewModel from, MainWindowViewModel to, int dropIndex)
  {
    if (from == to || !from.Map!.Tabs.CanTakeOut(tab))
    {
      return;
    }

    to.Map!.TakeIn(from.Map, tab, dropIndex);
    TakeOut(tab, from);
  }

  // A window for the system open, with a copy of another window's View choices and how its levels
  // look, not yet started on a place.
  private MainWindowViewModel NewWindowFrom(MainWindowViewModel from)
  {
    SystemMapViewModel source = from.Map!;
    MainWindowViewModel window = new MainWindowViewModel(this, dialogsForWindow, false);
    IOpenSystem openSystem = source.OpenSystem;
    window.ShowSystem(openSystem, codeEditorOpener.Open, backgroundRunner, codeCut!, changeListModes);

    MapViewState viewState = source.ViewStateCopy();
    window.Map!.ApplyViewState(viewState);

    return window;
  }

  private void Opened(MainWindowViewModel window, MainWindowViewModel from)
  {
    windows.Add(window);
    windowToasts[window] = toastsForWindow(window);
    WindowOpened?.Invoke(this, new WindowOpenedEventArgs(window, from));
  }

  // A tab gone to another window leaves its own; a window other than the primary left with none
  // closes.
  private void TakeOut(MapTabViewModel tab, MainWindowViewModel from)
  {
    from.Map!.Tabs.TakeOut(tab);
    if (from.Map.Tabs.Tabs.Count == 0)
    {
      CloseWindow(from);
    }
  }

  // The system opened is shown in every window, each with its own map of it. The system shown
  // before closes, letting go of its edit lock.
  private void Show(IOpenSystem openSystem)
  {
    IOpenSystem? shownSystem = Map?.OpenSystem;
    if (Map is not null)
    {
      Map.OpenSystem.Changed -= OnOpenSystemChanged;
      Map.OpenSystem.FolderChanged -= OnFolderChanged;
      Map.PropertyChanged -= OnMapPropertyChanged;
    }

    // Tabs and windows are never kept for another system: every window but the primary closes, and
    // the primary's new map starts with one tab.
    foreach (MainWindowViewModel secondary in windows.Where(window => !window.IsPrimary).ToList())
    {
      CloseWindow(secondary);
    }

    codeCut?.Close();
    codeCut = new SharedCodeCut(openSystem);
    foreach (MainWindowViewModel window in Windows)
    {
      window.ShowSystem(openSystem, codeEditorOpener.Open, backgroundRunner, codeCut, changeListModes);
    }

    shownSystem?.Close();
    openSystem.Changed += OnOpenSystemChanged;
    openSystem.FolderChanged += OnFolderChanged;
    Map!.PropertyChanged += OnMapPropertyChanged;
    NotifySystemShown();
  }

  private void NotifySystemShown()
  {
    OnPropertyChanged(nameof(Title));
    OnPropertyChanged(nameof(IsPlanOpen));
    OnPropertyChanged(nameof(IsReadOnly));
    OnPropertyChanged(nameof(LockBannerText));
    OnPropertyChanged(nameof(IsTakeOverShown));
    NotifyCommandsChanged();
  }

  // Whether each File and Edit command can run follows the open system, its plan and whether code
  // is generating.
  private void NotifyCommandsChanged()
  {
    SaveCommand.NotifyCanExecuteChanged();
    SavePlanAsCommand.NotifyCanExecuteChanged();
    EditSystemCodeLocationCommand.NotifyCanExecuteChanged();
    RefreshAllCodeCommand.NotifyCanExecuteChanged();
    TakeOverCommand.NotifyCanExecuteChanged();
    NewPlanCommand.NotifyCanExecuteChanged();
    EditPlanCommand.NotifyCanExecuteChanged();
    DeletePlanCommand.NotifyCanExecuteChanged();
    OpenPlanCommand.NotifyCanExecuteChanged();
    ClosePlanCommand.NotifyCanExecuteChanged();
    NewSystemCommand.NotifyCanExecuteChanged();
    OpenFileCommand.NotifyCanExecuteChanged();
    ShowCodeArtifactsCommand.NotifyCanExecuteChanged();
  }

  private void OnMapPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
  {
    if (args.PropertyName != nameof(SystemMapViewModel.IsGenerating))
    {
      return;
    }

    OpenWaitingHandOver();
    NotifyCommandsChanged();
  }

  /// <summary>
  /// Notes the window a write to the open system started in, so its change's toast shows there.
  /// </summary>
  public void NoteWriteStarted(MainWindowViewModel window) => lastWriter = window;

  /// <summary>
  /// Notes the window the architect works in now, where a reload's toast shows.
  /// </summary>
  public void NoteActivated(MainWindowViewModel window) => activeWindow = window;

  // A window's toasts, or the primary's if it has closed.
  private IToastService? ToastsOf(MainWindowViewModel? window)
  {
    if (window is null)
    {
      return toasts;
    }

    if (windowToasts.TryGetValue(window, out IToastService? windowToast))
    {
      return windowToast;
    }

    return toasts;
  }

  // Another app saved the system and it was read again: say so in the window the architect works
  // in, since the map just changed by itself.
  private void OnFolderChanged(object? sender, EventArgs args) => ToastsOf(activeWindow)?.Show(ToastWording.ReloadedText);

  private void OnOpenSystemChanged(object? sender, OpenSystemChangedEventArgs args)
  {
    // The toast shows in the window the change was made in.
    if (args.Summary is ChangeSummaryDto summary)
    {
      string text = ToastWording.TextOf(summary);
      ToastsOf(lastWriter)?.Show(text);
    }

    NotifySystemShown();
  }
}
