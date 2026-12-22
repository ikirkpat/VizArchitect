using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class CodeArtifactsCarryOverTests
{
  [AvaloniaFact]
  public async Task AskCodeArtifactsCarryOver_NamesBothPlacesAndReturnsTheChoice()
  {
    // Given
    Window owner = new Window();
    owner.Show();
    AvaloniaDialogService dialogs = new AvaloniaDialogService(() => owner);
    string machineFolder = Path.GetFullPath("/artifacts/shop");
    CodeArtifactsCarryOverQuestion question = new CodeArtifactsCarryOverQuestion(machineFolder, DialogText.CodeArtifactsInSystemFiles);

    // When
    Task<CodeArtifactsCarryOver?> asking = dialogs.AskCodeArtifactsCarryOver(question);
    Dispatcher.UIThread.RunJobs();
    Window dialog = Assert.Single(owner.OwnedWindows);
    string shownText = string.Join(" ", dialog.GetVisualDescendants().OfType<TextBlock>().Select(block => block.Text));
    ClickButton(dialog, DialogText.CodeArtifactsMove);

    // Then
    Assert.Equal(DialogText.CodeArtifactsCarryOverTitle, dialog.Title);
    Assert.Contains(machineFolder, shownText);
    Assert.Contains(DialogText.CodeArtifactsInSystemFiles, shownText);
    Assert.Equal(CodeArtifactsCarryOver.Move, await asking);
  }

  [AvaloniaFact]
  public async Task AskCodeArtifactsCarryOver_Cancel_ReturnsNull()
  {
    // Given
    Window owner = new Window();
    owner.Show();
    AvaloniaDialogService dialogs = new AvaloniaDialogService(() => owner);
    CodeArtifactsCarryOverQuestion question = new CodeArtifactsCarryOverQuestion(DialogText.CodeArtifactsInSystemFiles, Path.GetFullPath("/artifacts/shop"));

    // When
    Task<CodeArtifactsCarryOver?> asking = dialogs.AskCodeArtifactsCarryOver(question);
    Dispatcher.UIThread.RunJobs();
    Window dialog = Assert.Single(owner.OwnedWindows);
    ClickButton(dialog, DialogText.Cancel);

    // Then
    Assert.Null(await asking);
  }

  private static void ClickButton(Window dialog, string content)
  {
    Button button = dialog.GetVisualDescendants().OfType<Button>().Single(found => Equals(found.Content, content));
    button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    Dispatcher.UIThread.RunJobs();
  }
}
