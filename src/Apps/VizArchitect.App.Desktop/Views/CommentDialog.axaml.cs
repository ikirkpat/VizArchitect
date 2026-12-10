using Avalonia.Controls;
using Avalonia.Interactivity;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// Comment: the dialog that asks for a comment's text. Closes with true when OK is clicked, which
/// it can be only while the text isn't blank. Enter starts a new line, so OK isn't the default.
/// </summary>
public partial class CommentDialog : Window
{
  /// <summary>The name of the comment's text box.</summary>
  public const string CommentTextBoxName = "CommentTextBox";

  /// <summary>The name of the OK button.</summary>
  public const string OkButtonName = "OkButton";

  /// <summary>
  /// Creates the dialog for its view model.
  /// </summary>
  public CommentDialog(CommentDialogViewModel viewModel)
  {
    InitializeComponent();

    DataContext = viewModel;
    Opened += (sender, args) => this.FindControl<TextBox>(CommentTextBoxName)?.Focus();
  }

  private void OnOk(object? sender, RoutedEventArgs args) => Close(true);

  private void OnCancel(object? sender, RoutedEventArgs args) => Close(false);
}
