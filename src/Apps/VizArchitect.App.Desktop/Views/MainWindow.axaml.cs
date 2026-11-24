using Avalonia.Controls;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// The app's only window: the File menu and the map of the open system.
/// </summary>
public partial class MainWindow : Window
{
  /// <summary>The name of the File → New system menu item.</summary>
  public const string NewSystemMenuItemName = "NewSystemMenuItem";

  /// <summary>The name of the File → Open system menu item.</summary>
  public const string OpenSystemMenuItemName = "OpenSystemMenuItem";

  /// <summary>The name of the File → Save menu item.</summary>
  public const string SaveMenuItemName = "SaveMenuItem";

  /// <summary>The name of the File → Exit menu item.</summary>
  public const string ExitMenuItemName = "ExitMenuItem";

  /// <summary>The name of the map of the open system.</summary>
  public const string MapViewName = "MapView";

  private readonly MainWindowViewModel viewModel;
  private bool isCloseConfirmed;

  /// <summary>
  /// Creates the window for its view model.
  /// </summary>
  public MainWindow(MainWindowViewModel viewModel)
  {
    InitializeComponent();

    this.viewModel = viewModel;
    DataContext = viewModel;
    viewModel.CloseRequested += OnCloseRequested;
    Closing += OnClosing;
  }

  private void OnCloseRequested(object? sender, EventArgs args)
  {
    isCloseConfirmed = true;
    Close();
  }

  // Closing can't wait for the user's answer, so it's cancelled, and the window closes again
  // once the unsaved-work question says it may.
  private async void OnClosing(object? sender, WindowClosingEventArgs args)
  {
    if (isCloseConfirmed)
    {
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
