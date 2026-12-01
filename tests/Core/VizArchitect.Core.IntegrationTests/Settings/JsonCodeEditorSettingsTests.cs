using VizArchitect.Core.Settings;

namespace VizArchitect.Core.IntegrationTests.Settings;

public class JsonCodeEditorSettingsTests
{
  [Fact]
  public async Task SetCodeEditor_ThenRead_GivesItBack()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string settingsFile = temp.PathOf(Path.Combine("app-data", "code-editor.json"));
    CodeEditorChoice editor = new CodeEditorChoice("other", "subl {file}:{line}");
    await new JsonCodeEditorSettings(settingsFile).Set(editor);

    // When
    CodeEditorChoice? remembered = await new JsonCodeEditorSettings(settingsFile).Get();

    // Then
    Assert.Equal(editor, remembered);
  }

  [Fact]
  public async Task Read_WhenThereIsNoFile_GivesNoEditorAndHintNotShown()
  {
    // Given
    using TempFolder temp = new TempFolder();
    JsonCodeEditorSettings settings = new JsonCodeEditorSettings(temp.PathOf("code-editor.json"));

    // When
    CodeEditorChoice? editor = await settings.Get();
    bool hasShownHint = await settings.HasShownHint();

    // Then
    Assert.Null(editor);
    Assert.False(hasShownHint);
  }

  [Fact]
  public async Task MarkHintShown_ThenRead_IsShownAndKeepsTheEditor()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string settingsFile = temp.PathOf("code-editor.json");
    CodeEditorChoice editor = new CodeEditorChoice("vscode", null);
    JsonCodeEditorSettings settings = new JsonCodeEditorSettings(settingsFile);
    await settings.Set(editor);
    await settings.MarkHintShown();

    // When
    JsonCodeEditorSettings reread = new JsonCodeEditorSettings(settingsFile);
    bool hasShownHint = await reread.HasShownHint();
    CodeEditorChoice? remembered = await reread.Get();

    // Then
    Assert.True(hasShownHint);
    Assert.Equal(editor, remembered);
  }

  [Fact]
  public async Task Read_WhenTheFileIsNotJson_ThrowsIOExceptionNamingTheFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string settingsFile = temp.PathOf("code-editor.json");
    File.WriteAllText(settingsFile, "not json");
    JsonCodeEditorSettings settings = new JsonCodeEditorSettings(settingsFile);

    // When
    IOException exception = await Assert.ThrowsAsync<IOException>(() => settings.Get());

    // Then
    Assert.Contains(settingsFile, exception.Message);
  }
}
