using Avalonia.Controls;
using Avalonia.Interactivity;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// Asks what happens to the code artifacts in the place a save is moving them from. Closes with
/// the user's <see cref="CodeArtifactsCarryOver"/>, or null when they cancel the save.
/// </summary>
public partial class CodeArtifactsCarryOverDialog : Window
{
  /// <summary>
  /// Creates the dialog, for the designer.
  /// </summary>
  public CodeArtifactsCarryOverDialog()
    : this(new CodeArtifactsCarryOverQuestion(DialogText.CodeArtifactsInSystemFiles, DialogText.CodeArtifactsInSystemFiles))
  {
  }

  /// <summary>
  /// Creates the dialog for the places the code artifacts move between.
  /// </summary>
  public CodeArtifactsCarryOverDialog(CodeArtifactsCarryOverQuestion question)
  {
    InitializeComponent();
    QuestionText.Text = string.Format(DialogText.CodeArtifactsCarryOverQuestionFormat, question.FromPlace, question.ToPlace);
  }

  private void OnMove(object? sender, RoutedEventArgs args) => Close(CodeArtifactsCarryOver.Move);

  private void OnDelete(object? sender, RoutedEventArgs args) => Close(CodeArtifactsCarryOver.Delete);

  private void OnLeave(object? sender, RoutedEventArgs args) => Close(CodeArtifactsCarryOver.Leave);

  private void OnCancel(object? sender, RoutedEventArgs args) => Close(null);
}
