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

  /// <summary>
  /// Creates the window for its view model.
  /// </summary>
  public MainWindow(MainWindowViewModel viewModel)
  {
    InitializeComponent();

    DataContext = viewModel;
    viewModel.CloseRequested += (sender, args) => Close();
  }
}
