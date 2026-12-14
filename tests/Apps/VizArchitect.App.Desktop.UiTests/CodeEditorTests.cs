using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using VizArchitect.App.Desktop.Launching;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.UiTests;

public class CodeEditorTests
{
  [AvaloniaFact]
  public void EditCodeEditor_PickVsCodeAndOk_SavesThePick()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeMachineSettings settings = new FakeMachineSettings();
    MainWindowViewModel viewModel = new AppSessionViewModel(new FakeSystemSessions(), dialogs, settings, new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
    MainWindow window = new MainWindow(viewModel);
    dialogs.AnswerDialog(dialogViewModel =>
    {
      CodeEditorDialogViewModel dialog = (CodeEditorDialogViewModel)dialogViewModel;
      dialog.SelectedEditor = dialog.Editors.Single(editor => editor.Id == KnownCodeEditors.VsCodeId);
      return dialog.Confirm();
    });
    window.Show();
    MenuItem menuItem = window.FindControl<MenuItem>(MainWindow.CodeEditorMenuItemName)!;

    // When
    menuItem.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(WindowText.CodeEditor, menuItem.Header);
    Assert.Equal(new CodeEditorDto(KnownCodeEditors.VsCodeId, null), settings.Editor);
  }
}
