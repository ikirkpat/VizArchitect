using Avalonia.Input;
using Avalonia.Interactivity;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// Move to Region…: a search box over the system's regions, laid out like Move to Component…. The
/// arrow keys move through the list while typing, and Enter, a double-click or Move picks the
/// selected region and closes the dialog with true; a refusal shows under the list and the dialog
/// stays open. Cancel or Escape closes it with false.
/// </summary>
public partial class MoveToRegionDialog : RuleCheckedDialog
{
  /// <summary>The name of the search box.</summary>
  public const string SearchBoxName = "SearchBox";

  /// <summary>The name of the list of regions.</summary>
  public const string ChoiceListName = "ChoiceList";

  private readonly MoveToRegionDialogViewModel viewModel;

  /// <summary>
  /// Creates the dialog for its view model.
  /// </summary>
  public MoveToRegionDialog(MoveToRegionDialogViewModel viewModel)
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
      OnOk(sender, args);
      args.Handled = true;
    }
  }

  private void MoveSelection(int step)
  {
    int count = viewModel.Choices.Count;
    if (count == 0)
    {
      return;
    }

    int wanted = Math.Clamp(ChoiceList.SelectedIndex + step, 0, count - 1);
    ChoiceList.SelectedIndex = wanted;
    ChoiceList.ScrollIntoView(wanted);
  }

  private void OnChoiceDoubleTapped(object? sender, TappedEventArgs args) => OnOk(sender, args);
}
