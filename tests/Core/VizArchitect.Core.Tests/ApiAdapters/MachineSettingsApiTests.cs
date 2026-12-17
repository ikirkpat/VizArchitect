using VizArchitect.Core.Api;
using VizArchitect.Core.ApiAdapters;
using VizArchitect.Core.Settings;
using VizArchitect.Core.Tests.Fakes;

namespace VizArchitect.Core.Tests.ApiAdapters;

public class MachineSettingsApiTests
{
  [Fact]
  public async Task SetCodeEditor_SendsTheEditorToTheSettings()
  {
    // Given
    FakeCodeEditorSettings settings = new FakeCodeEditorSettings();
    MachineSettingsApi api = new MachineSettingsApi(settings);

    // When
    await api.SetCodeEditor(new CodeEditorDto("other", "subl {file}:{line}"));

    // Then
    Assert.Equal(new CodeEditorChoice("other", "subl {file}:{line}"), settings.Editor);
  }

  [Fact]
  public async Task ChangeListViewMode_PassesThrough()
  {
    // Given
    FakeCodeEditorSettings settings = new FakeCodeEditorSettings();
    MachineSettingsApi api = new MachineSettingsApi(settings);
    ChangeListViewMode? beforeAnyPick = await api.ChangeListViewMode();

    // When
    await api.SetChangeListViewMode(ChangeListViewMode.Structured);

    // Then
    Assert.Null(beforeAnyPick);
    Assert.Equal(ChangeListViewMode.Structured, await api.ChangeListViewMode());
    Assert.Equal(ChangeListViewMode.Structured, settings.Mode);
  }

  [Fact]
  public async Task CodeEditor_GivesTheSettingsPick()
  {
    // Given
    FakeCodeEditorSettings settings = new FakeCodeEditorSettings();
    settings.Editor = new CodeEditorChoice("rider", null);
    MachineSettingsApi api = new MachineSettingsApi(settings);

    // When
    CodeEditorDto? editor = await api.CodeEditor();

    // Then
    Assert.Equal(new CodeEditorDto("rider", null), editor);
  }

  [Fact]
  public async Task CodeEditor_WhenNoneIsPicked_IsNull()
  {
    // Given
    MachineSettingsApi api = new MachineSettingsApi(new FakeCodeEditorSettings());

    // When
    CodeEditorDto? editor = await api.CodeEditor();

    // Then
    Assert.Null(editor);
  }

  [Fact]
  public async Task MarkEditorHintShown_SendsItToTheSettings()
  {
    // Given
    FakeCodeEditorSettings settings = new FakeCodeEditorSettings();
    MachineSettingsApi api = new MachineSettingsApi(settings);

    // When
    await api.MarkEditorHintShown();

    // Then
    Assert.True(settings.IsHintShown);
  }
}
