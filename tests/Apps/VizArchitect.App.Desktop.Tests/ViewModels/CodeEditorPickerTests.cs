using VizArchitect.App.Desktop.Launching;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class CodeEditorPickerTests
{
  [Fact]
  public async Task Pick_WhenConfirmed_SavesThePick()
  {
    // Given
    FakeMachineSettings settings = new FakeMachineSettings();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerDialog(dialog =>
    {
      CodeEditorDialogViewModel editorDialog = (CodeEditorDialogViewModel)dialog;
      editorDialog.SelectedEditor = editorDialog.Editors.Single(editor => editor.Id == KnownCodeEditors.RiderId);
      return editorDialog.Confirm();
    });
    CodeEditorPicker picker = new CodeEditorPicker(settings, dialogs);

    // When
    await picker.Pick();

    // Then
    Assert.Equal(new CodeEditorDto(KnownCodeEditors.RiderId, null), settings.Editor);
  }

  [Fact]
  public async Task Pick_ShowsTheCurrentPickInTheDialog()
  {
    // Given
    FakeMachineSettings settings = new FakeMachineSettings();
    settings.Editor = new CodeEditorDto(KnownCodeEditors.VisualStudioId, null);
    ScriptedDialogService dialogs = new ScriptedDialogService();
    string? shownEditorId = null;
    dialogs.AnswerDialog(dialog =>
    {
      shownEditorId = ((CodeEditorDialogViewModel)dialog).SelectedEditor.Id;
      return false;
    });
    CodeEditorPicker picker = new CodeEditorPicker(settings, dialogs);

    // When
    await picker.Pick();

    // Then
    Assert.Equal(KnownCodeEditors.VisualStudioId, shownEditorId);
  }

  [Fact]
  public async Task Pick_WhenSavingFails_ShowsTheError()
  {
    // Given
    FakeMachineSettings settings = new FakeMachineSettings();
    settings.FailNextWriteWith(new IOException("The disk is full."));
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerDialog(dialog => ((CodeEditorDialogViewModel)dialog).Confirm());
    CodeEditorPicker picker = new CodeEditorPicker(settings, dialogs);

    // When
    await picker.Pick();

    // Then
    Assert.Equal(new[] { "The disk is full." }, dialogs.ErrorsShown);
    Assert.Null(settings.Editor);
  }
}
