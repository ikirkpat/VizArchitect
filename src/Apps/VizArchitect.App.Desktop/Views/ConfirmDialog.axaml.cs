using Avalonia.Controls;
using Avalonia.Interactivity;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// Asks the user to confirm something. Closes with true when confirmed. Cancel is the default
/// button, so pressing Enter doesn't confirm by accident.
/// </summary>
public partial class ConfirmDialog : Window
{
  /// <summary>
  /// Creates the dialog with its title, question and confirm button text.
  /// </summary>
  public ConfirmDialog(string title, string question, string confirmText)
  {
    InitializeComponent();

    Title = title;
    QuestionText.Text = question;
    ConfirmButton.Content = confirmText;
  }

  private void OnConfirm(object? sender, RoutedEventArgs args) => Close(true);

  private void OnCancel(object? sender, RoutedEventArgs args) => Close(false);
}
