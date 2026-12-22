using VizArchitect.Core.Api;
using VizArchitect.Core.ApiAdapters;
using VizArchitect.Core.Editing;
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
    MachineSettingsApi api = new MachineSettingsApi(settings, NewCodeArtifacts(new FakeCodeArtifactsFolders(), new FakeSystemFolderStore()));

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
    MachineSettingsApi api = new MachineSettingsApi(settings, NewCodeArtifacts(new FakeCodeArtifactsFolders(), new FakeSystemFolderStore()));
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
    MachineSettingsApi api = new MachineSettingsApi(settings, NewCodeArtifacts(new FakeCodeArtifactsFolders(), new FakeSystemFolderStore()));

    // When
    CodeEditorDto? editor = await api.CodeEditor();

    // Then
    Assert.Equal(new CodeEditorDto("rider", null), editor);
  }

  [Fact]
  public async Task CodeEditor_WhenNoneIsPicked_IsNull()
  {
    // Given
    MachineSettingsApi api = new MachineSettingsApi(new FakeCodeEditorSettings(), NewCodeArtifacts(new FakeCodeArtifactsFolders(), new FakeSystemFolderStore()));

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
    MachineSettingsApi api = new MachineSettingsApi(settings, NewCodeArtifacts(new FakeCodeArtifactsFolders(), new FakeSystemFolderStore()));

    // When
    await api.MarkEditorHintShown();

    // Then
    Assert.True(settings.IsHintShown);
  }

  [Fact]
  public async Task CodeArtifactsFolders_GivesEachEntry()
  {
    // Given
    FakeCodeArtifactsFolders folders = new FakeCodeArtifactsFolders();
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    string systemFile = Path.GetFullPath("/systems/shop/shop.vas");
    string folder = Path.GetFullPath("/artifacts/shop");
    await folders.Set(systemFile, folder);
    store.SizeByFolder[folder] = 512;
    MachineSettingsApi api = new MachineSettingsApi(new FakeCodeEditorSettings(), NewCodeArtifacts(folders, store));

    // When
    IReadOnlyList<CodeArtifactsFolderDto> entries = await api.CodeArtifactsFolders();

    // Then
    Assert.Equal(new[] { new CodeArtifactsFolderDto(systemFile, folder, 512, false) }, entries);
  }

  [Fact]
  public async Task DeleteCodeArtifacts_DeletesThroughTheMachinesCodeArtifacts()
  {
    // Given
    FakeCodeArtifactsFolders folders = new FakeCodeArtifactsFolders();
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    string systemFile = Path.GetFullPath("/systems/shop/shop.vas");
    string folder = Path.GetFullPath("/artifacts/shop");
    await folders.Set(systemFile, folder);
    MachineSettingsApi api = new MachineSettingsApi(new FakeCodeEditorSettings(), NewCodeArtifacts(folders, store));

    // When
    await api.DeleteCodeArtifacts(systemFile);

    // Then
    Assert.Equal(new[] { folder }, store.Deletes);
    Assert.Empty(folders.Entries);
  }

  private static MachineCodeArtifacts NewCodeArtifacts(FakeCodeArtifactsFolders folders, FakeSystemFolderStore store)
  {
    return new MachineCodeArtifacts(folders, store, new FakeDiskProbe(), new FakeEditLockStore(), FakeClock.AtTen(), Editor.Desktop());
  }
}
