using Avalonia.Controls;
using Avalonia.Interactivity;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// Edit → Code Artifacts on This Machine…: the code artifacts folders this machine keeps, each
/// with a Delete button that works right away; Close closes it.
/// </summary>
public partial class CodeArtifactsDialog : Window
{
  /// <summary>
  /// Creates the dialog for its view model.
  /// </summary>
  public CodeArtifactsDialog(CodeArtifactsDialogViewModel viewModel)
  {
    InitializeComponent();

    DataContext = viewModel;
  }

  private void OnClose(object? sender, RoutedEventArgs args) => Close(false);
}
