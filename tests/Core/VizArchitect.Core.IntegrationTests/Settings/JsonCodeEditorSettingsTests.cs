using VizArchitect.Core.Api;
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
  public async Task ChangeListViewMode_RoundTripsAndKeepsEditor()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string settingsFile = temp.PathOf("code-editor.json");
    CodeEditorChoice editor = new CodeEditorChoice("vscode", null);
    JsonCodeEditorSettings settings = new JsonCodeEditorSettings(settingsFile);
    ChangeListViewMode? fresh = await settings.ChangeListViewMode();
    await settings.Set(editor);
    await settings.MarkHintShown();
    await settings.SetChangeListViewMode(ChangeListViewMode.Compact);

    // When
    JsonCodeEditorSettings reread = new JsonCodeEditorSettings(settingsFile);
    ChangeListViewMode? mode = await reread.ChangeListViewMode();

    // Then
    Assert.Null(fresh);
    Assert.Equal(ChangeListViewMode.Compact, mode);
    Assert.Equal(editor, await reread.Get());
    Assert.True(await reread.HasShownHint());
    Assert.Contains("\"Compact\"", File.ReadAllText(settingsFile));
  }

  [Fact]
  public async Task OldFileWithoutMode_ReadsNull()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string settingsFile = temp.PathOf("code-editor.json");
    File.WriteAllText(settingsFile, "{\n  \"editor\": {\n    \"editorId\": \"rider\",\n    \"command\": null\n  },\n  \"hasShownHint\": true\n}");
    JsonCodeEditorSettings settings = new JsonCodeEditorSettings(settingsFile);

    // When
    ChangeListViewMode? mode = await settings.ChangeListViewMode();

    // Then
    Assert.Null(mode);
    Assert.Equal(new CodeEditorChoice("rider", null), await settings.Get());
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
