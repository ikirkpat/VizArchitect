using VizArchitect.App.Desktop.Launching;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class CodeEditorDialogViewModelTests
{
  [Fact]
  public void Editors_ListVsCodeRiderVisualStudioAndOther()
  {
    // Given
    CodeEditorDialogViewModel dialog = new CodeEditorDialogViewModel(null);

    // When
    IEnumerable<string> ids = dialog.Editors.Select(editor => editor.Id);

    // Then
    Assert.Equal(
      new[] { KnownCodeEditors.VsCodeId, KnownCodeEditors.RiderId, KnownCodeEditors.VisualStudioId, KnownCodeEditors.OtherId },
      ids);
    Assert.Equal(DialogText.CodeEditorTitle, dialog.Title);
  }

  [Fact]
  public void ForCurrent_PreselectsTheCurrentPick()
  {
    // Given
    CodeEditorDto current = new CodeEditorDto(KnownCodeEditors.OtherId, "subl {file}:{line}");

    // When
    CodeEditorDialogViewModel dialog = new CodeEditorDialogViewModel(current);

    // Then
    Assert.Equal(KnownCodeEditors.OtherId, dialog.SelectedEditor.Id);
    Assert.Equal("subl {file}:{line}", dialog.Command);
    Assert.True(dialog.IsCommandShown);
  }

  [Fact]
  public async Task Confirm_KnownEditor_GivesItAsPicked()
  {
    // Given
    CodeEditorDialogViewModel dialog = new CodeEditorDialogViewModel(null);
    dialog.SelectedEditor = dialog.Editors.Single(editor => editor.Id == KnownCodeEditors.RiderId);

    // When
    bool isClosed = await dialog.Confirm();

    // Then
    Assert.True(isClosed);
    Assert.Equal(new CodeEditorDto(KnownCodeEditors.RiderId, null), dialog.Picked);
  }

  [Fact]
  public async Task Confirm_OtherWithoutFilePlaceholder_ShowsTheReasonAndStaysOpen()
  {
    // Given
    CodeEditorDialogViewModel dialog = new CodeEditorDialogViewModel(null);
    dialog.SelectedEditor = dialog.Editors.Single(editor => editor.Id == KnownCodeEditors.OtherId);
    dialog.Command = "subl";

    // When
    bool isClosed = await dialog.Confirm();

    // Then
    Assert.False(isClosed);
    Assert.Equal(DialogText.CodeEditorCommandNeedsFile, dialog.ErrorMessage);
    Assert.Null(dialog.Picked);
  }

  [Fact]
  public async Task Confirm_OtherWithFilePlaceholder_GivesTheCommandAsPicked()
  {
    // Given
    CodeEditorDialogViewModel dialog = new CodeEditorDialogViewModel(null);
    dialog.SelectedEditor = dialog.Editors.Single(editor => editor.Id == KnownCodeEditors.OtherId);
    dialog.Command = "  subl {file}:{line}  ";

    // When
    bool isClosed = await dialog.Confirm();

    // Then
    Assert.True(isClosed);
    Assert.Equal(new CodeEditorDto(KnownCodeEditors.OtherId, "subl {file}:{line}"), dialog.Picked);
  }
}
