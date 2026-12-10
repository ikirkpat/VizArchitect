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
  // OK runs its write in the background; a second click while it runs does nothing.
  private bool isConfirming;

  /// <summary>
  /// Handles the OK button.
  /// </summary>
  protected async void OnOk(object? sender, RoutedEventArgs args)
  {
    if (isConfirming)
    {
      return;
    }

    RuleCheckedDialogViewModel viewModel = (RuleCheckedDialogViewModel)DataContext!;
    isConfirming = true;
    bool canClose;
    try
    {
      canClose = await viewModel.Confirm();
    }
    finally
    {
      isConfirming = false;
    }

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
