using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.UiTests;

public class CodeArtifactsDialogTests
{
  private static readonly string BankFile = Path.GetFullPath("/systems/bank/bank.vas");
  private static readonly string BankArtifacts = Path.GetFullPath("/artifacts/bank");

  [AvaloniaFact]
  public void CodeArtifactsMenuItem_WorksWithNoSystemOpen()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = TestWindows.NewPrimary(dialogs, new FakeSystemSessions());
    MainWindow window = new MainWindow(viewModel);
    bool isShown = false;
    dialogs.AnswerDialog(dialogViewModel =>
    {
      isShown = dialogViewModel is CodeArtifactsDialogViewModel;
      return Task.FromResult(false);
    });
    window.Show();
    MenuItem menuItem = window.FindControl<MenuItem>(MainWindow.CodeArtifactsMenuItemName)!;

    // When
    menuItem.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(WindowText.CodeArtifacts, menuItem.Header);
    Assert.True(isShown);
  }

  [AvaloniaFact]
  public async Task CodeArtifactsDialog_ListsFoldersAndDeletesOne()
  {
    // Given
    Window owner = new Window();
    owner.Show();
    FakeMachineSettings settings = new FakeMachineSettings();
    settings.CodeArtifactsFolderEntries.Add(new CodeArtifactsFolderDto(BankFile, BankArtifacts, 512, false));
    ScriptedDialogService questions = new ScriptedDialogService();
    questions.AnswerConfirm(true);
    CodeArtifactsDialogViewModel dialogViewModel = new CodeArtifactsDialogViewModel(settings, null, questions);
    await dialogViewModel.Load();
    AvaloniaDialogService dialogs = new AvaloniaDialogService(() => owner);

    // When
    _ = dialogs.ShowDialog(dialogViewModel);
    Dispatcher.UIThread.RunJobs();
    Window dialog = Assert.Single(owner.OwnedWindows);
    List<string?> textShown = VisibleTextIn(dialog);
    Button delete = dialog.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, DialogText.DeleteCodeArtifactsButton));
    delete.Command!.Execute(delete.CommandParameter);
    Dispatcher.UIThread.RunJobs();
    List<string?> textShownAfter = VisibleTextIn(dialog);

    // Then
    Assert.IsType<CodeArtifactsDialog>(dialog);
    Assert.Contains(BankFile, textShown);
    Assert.Contains(BankArtifacts, textShown);
    Assert.Contains(string.Format(DialogText.BytesFormat, 512), textShown);
    Assert.Contains(DialogText.SystemFileMissing, textShown);
    Assert.DoesNotContain(DialogText.SystemIsOpen, textShown);
    Assert.DoesNotContain(BankFile, textShownAfter);
    Assert.Contains(DialogText.NoCodeArtifactsOnMachine, textShownAfter);
    Assert.Equal(new[] { BankFile }, settings.DeletedCodeArtifacts);
  }

  private static List<string?> VisibleTextIn(Window dialog)
  {
    return dialog.GetVisualDescendants()
      .OfType<TextBlock>()
      .Where(block => block.IsEffectivelyVisible)
      .Select(block => block.Text)
      .ToList();
  }
}
