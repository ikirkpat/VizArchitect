using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// View → Show Hidden: a search box over the boxes hidden on the level shown. Picking boxes in the
/// list shows them right away; Close closes it.
/// </summary>
public partial class ShowHiddenDialog : Window
{
  /// <summary>The name of the search box.</summary>
  public const string SearchBoxName = "SearchBox";

  /// <summary>The name of the list of hidden boxes.</summary>
  public const string HiddenListName = "HiddenList";

  private readonly ShowHiddenDialogViewModel viewModel;

  /// <summary>
  /// Creates the dialog for its view model.
  /// </summary>
  public ShowHiddenDialog(ShowHiddenDialogViewModel viewModel)
  {
    InitializeComponent();

    this.viewModel = viewModel;
    DataContext = viewModel;
    Opened += (sender, args) => SearchBox.Focus();
  }

  // Showing the picked boxes changes the list under the selection, so it waits until the list has
  // finished handling the click.
  private void OnSelectionChanged(object? sender, SelectionChangedEventArgs args)
  {
    List<HiddenBoxViewModel> picked = HiddenList.SelectedItems!.OfType<HiddenBoxViewModel>().ToList();
    if (picked.Count == 0)
    {
      return;
    }

    Dispatcher.UIThread.Post(() => viewModel.Show(picked));
  }

  private void OnClose(object? sender, RoutedEventArgs args) => Close(false);
}
