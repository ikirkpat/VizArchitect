using Avalonia.Controls;
using Avalonia.Interactivity;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// A dialog window for a <see cref="RuleCheckedDialogViewModel"/>: OK closes it with true only if
/// the view model's <see cref="RuleCheckedDialogViewModel.Confirm"/> works; Cancel closes it with
/// false.
/// </summary>
public abstract class RuleCheckedDialog : Window
{
  /// <summary>
  /// Handles the OK button.
  /// </summary>
  protected void OnOk(object? sender, RoutedEventArgs args)
  {
    RuleCheckedDialogViewModel viewModel = (RuleCheckedDialogViewModel)DataContext!;
    bool canClose = viewModel.Confirm();
    if (!canClose)
    {
      return;
    }

    Close(true);
  }

  /// <summary>
  /// Handles the Cancel button.
  /// </summary>
  protected void OnCancel(object? sender, RoutedEventArgs args) => Close(false);
}
