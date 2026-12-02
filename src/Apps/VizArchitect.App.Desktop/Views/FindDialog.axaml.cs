using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// View → Find: a search box, with Search Entire System beside it, over the system's items. The
/// arrow keys move through the list while typing, and Enter or a double-click picks an item and
/// closes the dialog with true; Close or Escape closes it with false.
/// </summary>
public partial class FindDialog : Window
{
  /// <summary>The name of the search box.</summary>
  public const string SearchBoxName = "SearchBox";

  /// <summary>The name of the Search Entire System check box.</summary>
  public const string SearchEntireSystemBoxName = "SearchEntireSystemBox";

  /// <summary>The name of the list of items found.</summary>
  public const string ResultListName = "ResultList";

  /// <summary>The name of the color swatch on a found item the open plan changes.</summary>
  public const string PlanSwatchName = "PlanSwatch";

  /// <summary>The name of the label naming a found item's plan statuses.</summary>
  public const string PlanStatusLabelName = "PlanStatusLabel";

  private readonly FindDialogViewModel viewModel;

  /// <summary>
  /// Creates the dialog for its view model.
  /// </summary>
  public FindDialog(FindDialogViewModel viewModel)
  {
    InitializeComponent();

    this.viewModel = viewModel;
    DataContext = viewModel;
    Opened += (sender, args) => SearchBox.Focus();
    AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
  }

  // The arrow keys and Enter work on the list wherever the focus is, so typing never has to stop.
  private void OnKeyDown(object? sender, KeyEventArgs args)
  {
    if (args.Key == Key.Down)
    {
      MoveSelection(1);
      args.Handled = true;
      return;
    }

    if (args.Key == Key.Up)
    {
      MoveSelection(-1);
      args.Handled = true;
      return;
    }

    if (args.Key == Key.Enter)
    {
      PickSelected();
      args.Handled = true;
    }
  }

  private void MoveSelection(int step)
  {
    int count = viewModel.Results.Count;
    if (count == 0)
    {
      return;
    }

    int wanted = Math.Clamp(ResultList.SelectedIndex + step, 0, count - 1);
    ResultList.SelectedIndex = wanted;
    ResultList.ScrollIntoView(wanted);
  }

  private void OnResultDoubleTapped(object? sender, TappedEventArgs args) => PickSelected();

  private void PickSelected()
  {
    FoundItemViewModel? selected = viewModel.SelectedResult;
    if (selected is null)
    {
      return;
    }

    viewModel.Pick(selected);
    Close(true);
  }

  private void OnClose(object? sender, RoutedEventArgs args) => Close(false);
}
