using VizArchitect.App.Desktop.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One window of the app: its map of the open system and its View menu's commands. The File and
/// Edit menus, the title and the read-only banner belong to the <see cref="Session"/> every window
/// shares, and only the primary window shows File and Edit.
/// </summary>
public partial class MainWindowViewModel : ObservableObject
{
  private readonly IDialogService dialogs;

  [ObservableProperty]
  [NotifyCanExecuteChangedFor(nameof(FitToViewCommand))]
  [NotifyCanExecuteChangedFor(nameof(ResetLayoutCommand))]
  [NotifyCanExecuteChangedFor(nameof(GroupByFolderCommand))]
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
  [NotifyCanExecuteChangedFor(nameof(ToggleRegionsCommand))]
  [NotifyPropertyChangedFor(nameof(IsShowingRegions))]
  [NotifyPropertyChangedFor(nameof(IsGroupedByFolder))]
  [NotifyPropertyChangedFor(nameof(IsDiffsOnly))]
  [NotifyCanExecuteChangedFor(nameof(ToggleDiffsOnlyCommand))]
  [NotifyPropertyChangedFor(nameof(IsPrimarilyNodes))]
  [NotifyCanExecuteChangedFor(nameof(TogglePrimarilyNodesCommand))]
  [NotifyPropertyChangedFor(nameof(IsShowingRemoved))]
  [NotifyCanExecuteChangedFor(nameof(ToggleShowRemovedCommand))]
  [NotifyCanExecuteChangedFor(nameof(ShowTabCommand))]
  [NotifyCanExecuteChangedFor(nameof(NewTabCommand))]
  [NotifyCanExecuteChangedFor(nameof(AddTabCommand))]
  [NotifyCanExecuteChangedFor(nameof(CloseTabCommand))]
  [NotifyCanExecuteChangedFor(nameof(CloseOtherTabsCommand))]
  [NotifyCanExecuteChangedFor(nameof(SplitTabCommand))]
  [NotifyCanExecuteChangedFor(nameof(NewWindowCommand))]
  [NotifyCanExecuteChangedFor(nameof(AddNewWindowCommand))]
  private SystemMapViewModel? map;

  /// <summary>
  /// Creates a window's view model.
  /// </summary>
  /// <param name="session">What every window shares: the open system, File and Edit.</param>
  /// <param name="dialogsFor">
  /// Makes the service that shows dialogs and messages owned by this window, given the window.
  /// </param>
  /// <param name="isPrimary">Whether this is the window the app opened with.</param>
  public MainWindowViewModel(AppSessionViewModel session, Func<MainWindowViewModel, IDialogService> dialogsFor, bool isPrimary)
  {
    Session = session;
    dialogs = dialogsFor(this);
    IsPrimary = isPrimary;
  }

  /// <summary>
  /// What every window shares: the open system, the File and Edit commands, the title and the
  /// read-only banner.
  /// </summary>
  public AppSessionViewModel Session { get; }

  /// <summary>
  /// Whether this is the window the app opened with: the only one with the File and Edit menus,
  /// and the one whose closing exits the app.
  /// </summary>
  public bool IsPrimary { get; }

  /// <summary>
  /// Whether build units' code is grouped by folder rather than by namespace: View → Group Code by
  /// Folder is checked.
  /// </summary>
  public bool IsGroupedByFolder => Map?.Grouping == CodeGrouping.Folder;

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
  /// Whether the map shows regions: View → Architectural Shape View is checked.
  /// </summary>
  public bool IsShowingRegions => Map?.IsShowingRegions == true;

  /// <summary>
  /// Whether every level hides the boxes outside the open plan's diffs: View → Diffs → Show Only
  /// Diffs is checked.
  /// </summary>
  public bool IsDiffsOnly => Map?.IsDiffsOnly == true;

  /// <summary>
  /// Whether Show Only Diffs also hides the unchanged targets of changed lines: View → Diffs →
  /// Primarily Nodes is checked.
  /// </summary>
  public bool IsPrimarilyNodes => Map?.IsPrimarilyNodes == true;

  /// <summary>
  /// Whether the map shows what the open plan removes: View → Diffs → Show Removed is checked. On
  /// with no map, as a new map starts.
  /// </summary>
  public bool IsShowingRemoved => Map is null || Map.IsShowingRemoved;

  /// <summary>Whether boxes are laid out top to bottom: View → Layout → Top to Bottom is checked.</summary>
  public bool IsLayingOutTopToBottom => Map?.LayoutOrientation == LayoutOrientation.TopToBottom;

  /// <summary>Whether boxes are laid out left to right: View → Layout → Left to Right is checked.</summary>
  public bool IsLayingOutLeftToRight => Map?.LayoutOrientation == LayoutOrientation.LeftToRight;

  [RelayCommand(CanExecute = nameof(HasOpenSystem))]
  private void FitToView() => Map!.Level.RequestFitToView();

  // A tab clicked on the tab bar.
  [RelayCommand(CanExecute = nameof(HasOpenSystem))]
  private void ShowTab(MapTabViewModel? tab)
  {
    if (tab is null)
    {
      return;
    }

    Map!.ShowTab(tab);
  }

  // Ctrl+T: the one selected box in a new tab, or else the place shown.
  [RelayCommand(CanExecute = nameof(HasOpenSystem))]
  private void NewTab() => Map!.Navigator.OpenSelectedOrCurrent(OpenWay.NewTabInFront);

  // The tab bar's +: the place shown, in a new tab.
  [RelayCommand(CanExecute = nameof(HasOpenSystem))]
  private void AddTab() => Map!.Navigator.OpenCurrent(OpenWay.NewTabInFront);

  // A tab's ×, a middle-click on it, its menu's Close Tab, or Ctrl+W and Ctrl+F4 for the tab shown.
  [RelayCommand(CanExecute = nameof(HasOpenSystem))]
  private void CloseTab(MapTabViewModel? tab)
  {
    MapTabViewModel closed = tab ?? Map!.Tabs.Active;
    Map!.Tabs.Close(closed);
  }

  // A tab's menu: Close Other Tabs.
  [RelayCommand(CanExecute = nameof(HasOpenSystem))]
  private void CloseOtherTabs(MapTabViewModel? tab)
  {
    MapTabViewModel kept = tab ?? Map!.Tabs.Active;
    Map!.Tabs.CloseOthers(kept);
  }

  // Ctrl+Shift+N: the one selected box's place, or the place shown, in a new window.
  [RelayCommand(CanExecute = nameof(HasOpenSystem))]
  private void NewWindow() => Map!.Navigator.OpenSelectedOrCurrent(OpenWay.NewWindow);

  // View → Add New Window: the place shown, in a new window.
  [RelayCommand(CanExecute = nameof(HasOpenSystem))]
  private void AddNewWindow() => Map!.Navigator.OpenCurrent(OpenWay.NewWindow);

  // A tab's menu: Split to New Window moves the tab, with its history, to a new window of its own.
  // The primary window's last tab stays.
  [RelayCommand(CanExecute = nameof(HasOpenSystem))]
  private void SplitTab(MapTabViewModel? tab)
  {
    MapTabViewModel split = tab ?? Map!.Tabs.Active;
    Session.SplitToNewWindow(split, this);
  }

  // Ctrl+Shift+W, or the last tab closed: closes this window only. The primary window's closing
  // is the app's exit, which asks about unsaved work first.
  [RelayCommand]
  private async Task CloseWindow()
  {
    if (IsPrimary)
    {
      await Session.ExitCommand.ExecuteAsync(null);
      return;
    }

    Session.CloseWindow(this);
  }

  private void OnTabsEmptied(object? sender, EventArgs args) => CloseWindowCommand.Execute(null);

  private void OnWriteStarted(object? sender, EventArgs args) => Session.NoteWriteStarted(this);

  /// <summary>
  /// Notes that the architect works in this window now, so a reload's toast shows here.
  /// </summary>
  public void NoteActivated() => Session.NoteActivated(this);

  // Resetting moves back every box the user placed by hand, so it asks first. The regions shown are
  // reset too, which changes the system, unless it can't be changed now.
  [RelayCommand(CanExecute = nameof(HasOpenSystem))]
  private async Task ResetLayout()
  {
    MapLevelViewModel level = Map!.Level;
    bool shouldResetRegions = IsShowingRegions && level.CanResetRegions();
    string question = shouldResetRegions ? DialogText.ResetLayoutWithRegionsQuestion : DialogText.ResetLayoutQuestion;

    bool isConfirmed = await dialogs.Confirm(
      DialogText.ResetLayoutTitle,
      question,
      DialogText.ResetLayoutConfirm);

    if (!isConfirmed)
    {
      return;
    }

    if (shouldResetRegions)
    {
      await level.ResetRegions();
    }

    level.RequestResetLayout();
  }

  // View → Group Code by Folder switches this window's grouping: screen state only, never saved, so
  // it works while read only.
  [RelayCommand(CanExecute = nameof(HasOpenSystem))]
  private void GroupByFolder()
  {
    Map!.Grouping = IsGroupedByFolder ? CodeGrouping.Namespace : CodeGrouping.Folder;
    OnPropertyChanged(nameof(IsGroupedByFolder));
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
    IOpenSystem openSystem = Map!.OpenSystem;
    CodeScopeRef? scope = Map.Level.FindScope;
    CodeGrouping grouping = Map.Grouping;
    FindDialogViewModel dialog = new FindDialogViewModel(openSystem, scope, grouping, IsShowingRegions);
    bool isPicked = await dialogs.ShowDialog(dialog);
    if (!isPicked || dialog.Picked is null)
    {
      return;
    }

    Map.JumpTo(dialog.Picked, dialog.PickedWay);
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

  // View → Architectural Shape View: screen state only, never saved.
  [RelayCommand(CanExecute = nameof(HasOpenSystem))]
  private void ToggleRegions()
  {
    Map!.IsShowingRegions = !Map.IsShowingRegions;
  }

  // View → Diffs → Show Only Diffs: screen state only, never saved. The Diffs submenu shows only
  // while a plan is open.
  [RelayCommand(CanExecute = nameof(HasOpenSystem))]
  private void ToggleDiffsOnly() => Map!.ToggleDiffsOnly();

  // View → Diffs → Primarily Nodes: screen state only, never saved.
  [RelayCommand(CanExecute = nameof(HasOpenSystem))]
  private void TogglePrimarilyNodes() => Map!.TogglePrimarilyNodes();

  // View → Diffs → Show Removed: screen state only, never saved.
  [RelayCommand(CanExecute = nameof(HasOpenSystem))]
  private void ToggleShowRemoved() => Map!.ToggleShowRemoved();

  /// <summary>
  /// Shows a system just opened on a new map of this window's own, closing the map shown before.
  /// </summary>
  /// <param name="openSystem">The system the session opened.</param>
  /// <param name="openInEditor">Opens a box's code in the code editor.</param>
  /// <param name="backgroundRunner">Runs the map's slow work off the UI thread.</param>
  /// <param name="codeCut">The code item cut, shared by every window of the system.</param>
  /// <param name="changeListModes">The change list view mode last picked in the app, which the map's change list starts in.</param>
  public void ShowSystem(
    IOpenSystem openSystem,
    Func<CodeSpotDto, Task> openInEditor,
    IBackgroundRunner backgroundRunner,
    SharedCodeCut codeCut,
    ChangeListModeMemory changeListModes)
  {
    Map?.Close();
    Map = new SystemMapViewModel(openSystem, dialogs, openInEditor, backgroundRunner, codeCut, changeListModes);
  }

  private bool HasOpenSystem() => Map is not null;

  partial void OnMapChanged(SystemMapViewModel? oldValue, SystemMapViewModel? newValue)
  {
    if (oldValue is not null)
    {
      oldValue.PropertyChanged -= OnMapPropertyChanged;
      oldValue.Tabs.Emptied -= OnTabsEmptied;
      oldValue.Activity.WriteStarted -= OnWriteStarted;
    }

    if (newValue is not null)
    {
      newValue.PropertyChanged += OnMapPropertyChanged;
      newValue.Tabs.Emptied += OnTabsEmptied;
      newValue.Tabs.KeepsLastTab = IsPrimary;
      newValue.Activity.WriteStarted += OnWriteStarted;
      newValue.Navigator.OpenNewWindow = (place, arrival) => Session.OpenWindow(this, place, arrival);
    }
  }

  private void OnMapPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
  {
    // The map turns Diffs Only on and off, from the menu or when the plan closes.
    if (args.PropertyName == nameof(SystemMapViewModel.IsDiffsOnly))
    {
      OnPropertyChanged(nameof(IsDiffsOnly));
    }

    // Picking a region in a list turns the regions on.
    if (args.PropertyName == nameof(SystemMapViewModel.IsShowingRegions))
    {
      OnPropertyChanged(nameof(IsShowingRegions));
    }

    if (args.PropertyName == nameof(SystemMapViewModel.IsPrimarilyNodes))
    {
      OnPropertyChanged(nameof(IsPrimarilyNodes));
    }

    if (args.PropertyName == nameof(SystemMapViewModel.IsShowingRemoved))
    {
      OnPropertyChanged(nameof(IsShowingRemoved));
    }
  }
}
