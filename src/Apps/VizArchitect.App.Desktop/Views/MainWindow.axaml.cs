using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Notifications;
using Avalonia.Input;
using Avalonia.Interactivity;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// The app's only window: the File and Edit menus and the map of the open system.
/// </summary>
public partial class MainWindow : Window
{
  /// <summary>The name of the File → New system menu item.</summary>
  public const string NewSystemMenuItemName = "NewSystemMenuItem";

  /// <summary>The name of the File → Open… menu item.</summary>
  public const string OpenMenuItemName = "OpenMenuItem";

  /// <summary>The name of the File → Save menu item.</summary>
  public const string SaveMenuItemName = "SaveMenuItem";

  /// <summary>The name of the File → Save As… menu item.</summary>
  public const string SavePlanAsMenuItemName = "SavePlanAsMenuItem";

  /// <summary>The name of the File → Exit menu item.</summary>
  public const string ExitMenuItemName = "ExitMenuItem";

  /// <summary>The name of the File menu.</summary>
  public const string FileMenuName = "FileMenu";

  /// <summary>The name of the Edit menu.</summary>
  public const string EditMenuName = "EditMenu";

  /// <summary>The name of the Edit → Edit System… menu item.</summary>
  public const string EditSystemMenuItemName = "EditSystemMenuItem";

  /// <summary>The name of the Edit → Edit System Code Location menu item.</summary>
  public const string EditSystemCodeLocationMenuItemName = "EditSystemCodeLocationMenuItem";

  /// <summary>The name of the Edit → Code Editor… menu item.</summary>
  public const string CodeEditorMenuItemName = "CodeEditorMenuItem";

  /// <summary>The name of the Edit → Code Artifacts on This Machine… menu item.</summary>
  public const string CodeArtifactsMenuItemName = "CodeArtifactsMenuItem";

  /// <summary>The name of View → Fit to View.</summary>
  public const string FitToViewMenuItemName = "FitToViewMenuItem";

  /// <summary>The name of View → Reset Layout.</summary>
  public const string ResetLayoutMenuItemName = "ResetLayoutMenuItem";

  /// <summary>The name of the overlay shown over the window while a system opens.</summary>
  public const string OpeningOverlayName = "OpeningOverlay";

  /// <summary>The name of the map of the open system.</summary>
  public const string MapViewName = "MapView";

  /// <summary>The name of the tab bar under the menus.</summary>
  public const string TabBarName = "TabBar";

  /// <summary>The name of the Edit menu's Refresh All Code item.</summary>
  public const string RefreshAllCodeMenuItemName = "RefreshAllCodeMenuItem";

  /// <summary>The name of the View menu.</summary>
  public const string ViewMenuName = "ViewMenu";

  /// <summary>The name of View → Add New Window.</summary>
  public const string AddNewWindowMenuItemName = "AddNewWindowMenuItem";

  /// <summary>The name of the View menu's Show External Packages item.</summary>
  public const string ShowExternalPackagesMenuItemName = "ShowExternalPackagesMenuItem";

  /// <summary>The name of the View menu's Layout submenu.</summary>
  public const string LayoutMenuItemName = "LayoutMenuItem";

  /// <summary>The name of View → Layout → Top to Bottom.</summary>
  public const string LayoutTopToBottomMenuItemName = "LayoutTopToBottomMenuItem";

  /// <summary>The name of View → Layout → Left to Right.</summary>
  public const string LayoutLeftToRightMenuItemName = "LayoutLeftToRightMenuItem";

  /// <summary>The name of the View menu's Hide All Connections item.</summary>
  public const string HideAllConnectionsMenuItemName = "HideAllConnectionsMenuItem";

  /// <summary>The name of the View menu's Show All Connections item.</summary>
  public const string ShowAllConnectionsMenuItemName = "ShowAllConnectionsMenuItem";

  /// <summary>The name of the View menu's Find item.</summary>
  public const string FindMenuItemName = "FindMenuItem";

  /// <summary>The Plan menu's name, for tests.</summary>
  public const string PlanMenuName = "PlanMenu";

  /// <summary>Plan → New Plan…'s name, for tests.</summary>
  public const string NewPlanMenuItemName = "NewPlanMenuItem";

  /// <summary>Plan → Open Plan…'s name, for tests.</summary>
  public const string OpenPlanMenuItemName = "OpenPlanMenuItem";

  /// <summary>Plan → Close Plan's name, for tests.</summary>
  public const string ClosePlanMenuItemName = "ClosePlanMenuItem";

  /// <summary>Plan → Edit Plan…'s name, for tests.</summary>
  public const string EditPlanMenuItemName = "EditPlanMenuItem";

  /// <summary>Plan → Delete Plan…'s name, for tests.</summary>
  public const string DeletePlanMenuItemName = "DeletePlanMenuItem";

  /// <summary>The name of the View menu's Show Other Build Units item.</summary>
  public const string ShowOtherBuildUnitsMenuItemName = "ShowOtherBuildUnitsMenuItem";

  /// <summary>The name of the View menu's Architectural Shape View item.</summary>
  public const string ArchitecturalShapeViewMenuItemName = "ArchitecturalShapeViewMenuItem";

  /// <summary>The name of the View menu's Diffs submenu.</summary>
  public const string DiffsMenuItemName = "DiffsMenuItem";

  /// <summary>The name of View → Diffs → Show Only Diffs.</summary>
  public const string ShowOnlyDiffsMenuItemName = "ShowOnlyDiffsMenuItem";

  /// <summary>The name of View → Diffs → Primarily Nodes.</summary>
  public const string PrimarilyNodesMenuItemName = "PrimarilyNodesMenuItem";

  /// <summary>The name of View → Diffs → Show Removed.</summary>
  public const string ShowRemovedMenuItemName = "ShowRemovedMenuItem";

  /// <summary>The name of View → Diffs → Expand Diffs.</summary>
  public const string ExpandDiffsMenuItemName = "ExpandDiffsMenuItem";

  /// <summary>The name of the View menu's Line Labels submenu.</summary>
  public const string LineLabelsMenuItemName = "LineLabelsMenuItem";

  /// <summary>The name of the View menu's Show Platform Libraries item.</summary>
  public const string ShowPlatformLibrariesMenuItemName = "ShowPlatformLibrariesMenuItem";

  /// <summary>The name of the View menu's Group Code by Folder item.</summary>
  public const string GroupCodeByFolderMenuItemName = "GroupCodeByFolderMenuItem";

  /// <summary>The name of the View menu's Show Hidden item.</summary>
  public const string ShowHiddenMenuItemName = "ShowHiddenMenuItem";

  /// <summary>The name of the View menu's Show All Hidden item.</summary>
  public const string ShowAllHiddenMenuItemName = "ShowAllHiddenMenuItem";

  /// <summary>The name of the read-only banner above the map.</summary>
  public const string LockBannerName = "LockBanner";

  /// <summary>The name of the read-only banner's text.</summary>
  public const string LockBannerTextName = "LockBannerText";

  /// <summary>The name of the read-only banner's Take Over button.</summary>
  public const string TakeOverButtonName = "TakeOverButton";

  /// <summary>The name of the area in the window's corner where toasts stack.</summary>
  public const string ToastAreaName = "ToastArea";

  private readonly MainWindowViewModel viewModel;
  private bool isCloseConfirmed;
  private readonly List<MainWindow> openedWindows = new List<MainWindow>();
  private readonly TabDragCoordinator? dragCoordinator;

  /// <summary>
  /// The area in the window's corner where toasts that confirm a change stack.
  /// </summary>
  public WindowNotificationManager Toasts => ToastArea;

  /// <summary>
  /// The window's tab bar.
  /// </summary>
  public MapTabBar TabStrip => TabBar;

  /// <summary>
  /// The windows opened after this one, for the primary window, which opens them all.
  /// </summary>
  public IReadOnlyList<MainWindow> OpenedWindows => openedWindows;

  /// <summary>
  /// Creates the window for its view model.
  /// </summary>
  public MainWindow(MainWindowViewModel viewModel)
  {
    InitializeComponent();

    this.viewModel = viewModel;
    DataContext = viewModel;
    SetMenuShortcuts(viewModel);
    SetTabShortcuts(viewModel);
    viewModel.Session.CloseRequested += OnCloseRequested;
    if (viewModel.IsPrimary)
    {
      viewModel.Session.BringToFrontRequested += OnBringToFrontRequested;
      viewModel.Session.WindowOpened += OnWindowOpened;
      dragCoordinator = new TabDragCoordinator(viewModel.Session);
      dragCoordinator.Register(this);
    }

    viewModel.Session.WindowClosed += OnWindowClosed;
    Closed += OnClosed;
    Activated += (sender, args) => viewModel.NoteActivated();

    Opened += OnOpened;
    Closing += OnClosing;
    AddHandler(PointerPressedEvent, OnPointerPressedAnywhere, RoutingStrategies.Tunnel);
  }

  // The command key is Ctrl on Windows and Linux and Cmd on macOS. A window key binding runs each
  // menu item's command (a HotKey on an item inside a closed submenu never fires), and the item's
  // InputGesture shows the shortcut in the menu.
  private void SetMenuShortcuts(MainWindowViewModel viewModel)
  {
    KeyModifiers commandModifiers = PlatformKeys.CommandModifiers();
    KeyModifiers commandAlt = commandModifiers | KeyModifiers.Alt;
    KeyModifiers commandShift = commandModifiers | KeyModifiers.Shift;
    AppSessionViewModel session = viewModel.Session;

    SetShortcut(NewSystemMenuItem, new KeyGesture(Key.N, commandModifiers), session.NewSystemCommand);
    SetShortcut(OpenMenuItem, new KeyGesture(Key.O, commandModifiers), session.OpenFileCommand);
    SetShortcut(SaveMenuItem, new KeyGesture(Key.S, commandModifiers), session.SaveCommand);
    SetShortcut(SavePlanAsMenuItem, new KeyGesture(Key.S, commandAlt), session.SavePlanAsCommand);
    SetShortcut(EditSystemCodeLocationMenuItem, new KeyGesture(Key.L, commandShift), session.EditSystemCodeLocationCommand);
    SetShortcut(RefreshAllCodeMenuItem, new KeyGesture(Key.R, commandModifiers), session.RefreshAllCodeCommand);
    SetShortcut(FitToViewMenuItem, new KeyGesture(Key.D0, commandModifiers), viewModel.FitToViewCommand);
    SetShortcut(ResetLayoutMenuItem, new KeyGesture(Key.L, commandModifiers), viewModel.ResetLayoutCommand);
    AddNewWindowMenuItem.InputGesture = NewWindowGesture();
  }

  // Tab shortcuts have no menu item, as in a web browser: Ctrl+T opens a new tab.
  private void SetTabShortcuts(MainWindowViewModel viewModel)
  {
    KeyModifiers commandModifiers = PlatformKeys.CommandModifiers();
    KeyModifiers commandShift = commandModifiers | KeyModifiers.Shift;
    KeyGesture newWindow = NewWindowGesture();

    AddKeyBinding(new KeyGesture(Key.T, commandModifiers), viewModel.NewTabCommand);
    AddKeyBinding(new KeyGesture(Key.W, commandModifiers), viewModel.CloseTabCommand);
    AddKeyBinding(new KeyGesture(Key.F4, KeyModifiers.Control), viewModel.CloseTabCommand);
    AddKeyBinding(newWindow, viewModel.NewWindowCommand);
    AddKeyBinding(new KeyGesture(Key.W, commandShift), viewModel.CloseWindowCommand);
  }

  // Ctrl+Shift+N, the menu's Add New Window shortcut and the key that opens a new window.
  private static KeyGesture NewWindowGesture()
  {
    KeyModifiers commandModifiers = PlatformKeys.CommandModifiers();
    return new KeyGesture(Key.N, commandModifiers | KeyModifiers.Shift);
  }

  private void SetShortcut(MenuItem menuItem, KeyGesture gesture, ICommand command)
  {
    menuItem.InputGesture = gesture;
    AddKeyBinding(gesture, command);
  }

  private void AddKeyBinding(KeyGesture gesture, ICommand command)
  {
    KeyBinding binding = new KeyBinding();
    binding.Gesture = gesture;
    binding.Command = command;
    KeyBindings.Add(binding);
  }

  // The system or plan file the app was started with opens once the window shows, so an error about it
  // has the window as its owner.
  private async void OnOpened(object? sender, EventArgs args)
  {
    await viewModel.Session.OpenStartupFile();
  }

  // A window opened from any window: the primary shows it, its boxes where the window it was
  // opened from put them.
  private void OnWindowOpened(object? sender, WindowOpenedEventArgs args)
  {
    MainWindow window = new MainWindow(args.Window);
    MainWindow from = openedWindows.Prepend(this).First(candidate => candidate.viewModel == args.From);
    SystemMapViewModel sourceMap = args.From.Map!;
    SystemMapViewModel openedMap = args.Window.Map!;

    MapCanvas fromCanvas = from.Canvas;

    Func<MapLevelViewModel, MapLevelViewModel?> sameLevelIn = level =>
    {
      MapPlace place = sourceMap.PlaceOf(level);

      return openedMap.LevelFor(place);
    };

    window.Canvas.CopyLayoutFrom(fromCanvas, sameLevelIn);

    openedWindows.Add(window);
    dragCoordinator!.Register(window);
    window.Show();
  }

  // A window other than the primary closed, from its key, its last tab or its X: the primary
  // forgets it, and the window itself closes if it isn't closing already.
  private void OnWindowClosed(object? sender, MainWindowViewModel closed)
  {
    openedWindows.RemoveAll(window => window.viewModel == closed);
    dragCoordinator?.Unregister(closed);
    if (closed == viewModel && !isCloseConfirmed)
    {
      isCloseConfirmed = true;
      Close();
    }
  }

  // A closed window stops following the session.
  private void OnClosed(object? sender, EventArgs args)
  {
    viewModel.Session.CloseRequested -= OnCloseRequested;
    viewModel.Session.BringToFrontRequested -= OnBringToFrontRequested;
    viewModel.Session.WindowOpened -= OnWindowOpened;
    viewModel.Session.WindowClosed -= OnWindowClosed;
  }

  private MapCanvas Canvas => MapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;

  private void OnCloseRequested(object? sender, EventArgs args)
  {
    isCloseConfirmed = true;
    Close();
  }

  // A later launch handed over a plan file: the window comes back from the taskbar and to the
  // front, so the user sees it open.
  private void OnBringToFrontRequested(object? sender, EventArgs args)
  {
    if (WindowState == WindowState.Minimized)
    {
      WindowState = WindowState.Normal;
    }

    Activate();
  }

  // The mouse's back and forward buttons move through the map's history from anywhere in the
  // window, as in a web browser. Tunneling sees them before the map takes the press.
  private void OnPointerPressedAnywhere(object? sender, PointerPressedEventArgs args)
  {
    PointerUpdateKind kind = args.GetCurrentPoint(this).Properties.PointerUpdateKind;
    ICommand? command = kind switch
    {
      PointerUpdateKind.XButton1Pressed => viewModel.Map?.GoBackCommand,
      PointerUpdateKind.XButton2Pressed => viewModel.Map?.GoForwardCommand,
      _ => null,
    };
    if (command is null)
    {
      return;
    }

    if (command.CanExecute(null))
    {
      command.Execute(null);
    }

    args.Handled = true;
  }

  // A window other than the primary closes on its own, never asking. The primary's X is the app's
  // exit: closing can't wait for the unsaved-work answer, so it's cancelled, and once the answer
  // says it may, the session closes every window and the system, letting go of its edit lock.
  private async void OnClosing(object? sender, WindowClosingEventArgs args)
  {
    if (isCloseConfirmed)
    {
      return;
    }

    if (!viewModel.IsPrimary)
    {
      isCloseConfirmed = true;
      viewModel.Session.CloseWindow(viewModel);
      return;
    }

    args.Cancel = true;
    await viewModel.Session.ConfirmExit();
  }
}
