using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Notifications;
using Avalonia.Input;
using Avalonia.Interactivity;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// The app's only window: the File and Edit menus and the map of the open system.
/// </summary>
public partial class MainWindow : Window
{
  /// <summary>The name of the File → New system menu item.</summary>
  public const string NewSystemMenuItemName = "NewSystemMenuItem";

  /// <summary>The name of the File → Open system menu item.</summary>
  public const string OpenSystemMenuItemName = "OpenSystemMenuItem";

  /// <summary>The name of the File → Save menu item.</summary>
  public const string SaveMenuItemName = "SaveMenuItem";

  /// <summary>The name of the File → Save As… menu item.</summary>
  public const string SavePlanAsMenuItemName = "SavePlanAsMenuItem";

  /// <summary>The name of the File → Exit menu item.</summary>
  public const string ExitMenuItemName = "ExitMenuItem";

  /// <summary>The name of the Edit menu.</summary>
  public const string EditMenuName = "EditMenu";

  /// <summary>The name of the Edit → Edit System Code Location menu item.</summary>
  public const string EditSystemCodeLocationMenuItemName = "EditSystemCodeLocationMenuItem";

  /// <summary>The name of the Edit → Code Editor… menu item.</summary>
  public const string CodeEditorMenuItemName = "CodeEditorMenuItem";

  /// <summary>The name of View → Fit to View.</summary>
  public const string FitToViewMenuItemName = "FitToViewMenuItem";

  /// <summary>The name of View → Reset Layout.</summary>
  public const string ResetLayoutMenuItemName = "ResetLayoutMenuItem";

  /// <summary>The name of the overlay shown over the window while a system opens.</summary>
  public const string OpeningOverlayName = "OpeningOverlay";

  /// <summary>The name of the map of the open system.</summary>
  public const string MapViewName = "MapView";

  /// <summary>The name of the Edit menu's Refresh All Code item.</summary>
  public const string RefreshAllCodeMenuItemName = "RefreshAllCodeMenuItem";

  /// <summary>The name of the View menu.</summary>
  public const string ViewMenuName = "ViewMenu";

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

  /// <summary>The name of the View menu's Diffs Only item.</summary>
  public const string DiffsOnlyMenuItemName = "DiffsOnlyMenuItem";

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

  /// <summary>
  /// The area in the window's corner where toasts that confirm a change stack.
  /// </summary>
  public WindowNotificationManager Toasts => ToastArea;

  /// <summary>
  /// Creates the window for its view model.
  /// </summary>
  public MainWindow(MainWindowViewModel viewModel)
  {
    InitializeComponent();

    this.viewModel = viewModel;
    DataContext = viewModel;
    SetMenuShortcuts(viewModel);
    viewModel.CloseRequested += OnCloseRequested;
    viewModel.BringToFrontRequested += OnBringToFrontRequested;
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
    SetShortcut(NewSystemMenuItem, new KeyGesture(Key.N, commandModifiers), viewModel.NewSystemCommand);
    SetShortcut(OpenSystemMenuItem, new KeyGesture(Key.O, commandModifiers), viewModel.OpenSystemCommand);
    SetShortcut(SaveMenuItem, new KeyGesture(Key.S, commandModifiers), viewModel.SaveCommand);
    SetShortcut(SavePlanAsMenuItem, new KeyGesture(Key.S, commandModifiers | KeyModifiers.Alt), viewModel.SavePlanAsCommand);

    SetShortcut(
      EditSystemCodeLocationMenuItem,
      new KeyGesture(Key.L, commandModifiers | KeyModifiers.Shift),
      viewModel.EditSystemCodeLocationCommand);

    SetShortcut(RefreshAllCodeMenuItem, new KeyGesture(Key.R, commandModifiers), viewModel.RefreshAllCodeCommand);
    SetShortcut(FitToViewMenuItem, new KeyGesture(Key.D0, commandModifiers), viewModel.FitToViewCommand);
    SetShortcut(ResetLayoutMenuItem, new KeyGesture(Key.L, commandModifiers), viewModel.ResetLayoutCommand);
  }

  private void SetShortcut(MenuItem menuItem, KeyGesture gesture, ICommand command)
  {
    menuItem.InputGesture = gesture;

    KeyBinding binding = new KeyBinding();
    binding.Gesture = gesture;
    binding.Command = command;
    KeyBindings.Add(binding);
  }

  // The system or plan file the app was started with opens once the window shows, so an error about it
  // has the window as its owner.
  private async void OnOpened(object? sender, EventArgs args)
  {
    await viewModel.OpenStartupFile();
  }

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

  // Closing can't wait for the user's answer, so it's cancelled, and the window closes again
  // once the unsaved-work question says it may. Then the open system is closed, letting go of its
  // edit lock.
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

  private async void OnClosing(object? sender, WindowClosingEventArgs args)
  {
    if (isCloseConfirmed)
    {
      viewModel.CloseOpenSystem();
      return;
    }

    args.Cancel = true;
    bool canClose = await viewModel.ConfirmClose();
    if (!canClose)
    {
      return;
    }

    isCloseConfirmed = true;
    Close();
  }
}
