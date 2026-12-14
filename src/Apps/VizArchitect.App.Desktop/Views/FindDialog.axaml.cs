using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using VizArchitect.App.Desktop.Map;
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
    ResultList.AddHandler(PointerPressedEvent, OnResultPressed, RoutingStrategies.Tunnel);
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
      // Ctrl+Enter opens in a new tab and Ctrl+Shift+Enter in a new window, as a click does.
      OpenWay way = OpenGesture.WayOf(MouseButton.Left, args.KeyModifiers, OpenGesture.SingleClickCount, true) ?? OpenWay.InPlace;
      Pick(viewModel.SelectedResult, way);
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

  // The item double-clicked, rather than the one selected: the command key's clicks toggle the
  // selection.
  private void OnResultDoubleTapped(object? sender, TappedEventArgs args)
  {
    OpenWay way = OpenGesture.WayOf(MouseButton.Left, args.KeyModifiers, OpenGesture.DoubleClickCount, false) ?? OpenWay.InPlace;
    FoundItemViewModel? picked = ResultOf(args.Source) ?? viewModel.SelectedResult;
    Pick(picked, way);
  }

  // A middle-click picks the item under the pointer for a tab behind.
  private void OnResultPressed(object? sender, PointerPressedEventArgs args)
  {
    if (!args.GetCurrentPoint(ResultList).Properties.IsMiddleButtonPressed || ResultOf(args.Source) is not FoundItemViewModel result)
    {
      return;
    }

    Pick(result, OpenWay.NewTabBehind);
    args.Handled = true;
  }

  // A result's menu: Open in New Tab.
  private void OnOpenInNewTabClick(object? sender, RoutedEventArgs args)
  {
    FoundItemViewModel? picked = ResultOf(sender);
    Pick(picked, OpenWay.NewTabInFront);
  }

  // A result's menu: Split to New Window.
  private void OnSplitToNewWindowClick(object? sender, RoutedEventArgs args)
  {
    FoundItemViewModel? picked = ResultOf(sender);
    Pick(picked, OpenWay.NewWindow);
  }

  private static FoundItemViewModel? ResultOf(object? source)
  {
    if (source is not StyledElement element)
    {
      return null;
    }

    return element.DataContext as FoundItemViewModel;
  }

  private void Pick(FoundItemViewModel? result, OpenWay way)
  {
    if (result is null)
    {
      return;
    }

    viewModel.Pick(result, way);
    Close(true);
  }

  private void OnClose(object? sender, RoutedEventArgs args) => Close(false);
}
