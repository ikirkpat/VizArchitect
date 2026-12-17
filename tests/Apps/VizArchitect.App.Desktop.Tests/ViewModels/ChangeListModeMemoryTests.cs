using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class ChangeListModeMemoryTests
{
  [Fact]
  public async Task Load_NoneSaved_IsMinimal()
  {
    // Given
    ChangeListModeMemory memory = NewMemory(new FakeMachineSettings(), new ScriptedDialogService());

    // When
    await memory.Load();

    // Then
    Assert.Equal(ChangeListViewMode.Minimal, memory.Last);
  }

  [Fact]
  public async Task Load_Saved_IsThatMode()
  {
    // Given
    FakeMachineSettings settings = new FakeMachineSettings();
    settings.Mode = ChangeListViewMode.Structured;
    ChangeListModeMemory memory = NewMemory(settings, new ScriptedDialogService());

    // When
    await memory.Load();

    // Then
    Assert.Equal(ChangeListViewMode.Structured, memory.Last);
  }

  [Fact]
  public async Task Note_KeepsAndSaves()
  {
    // Given
    FakeMachineSettings settings = new FakeMachineSettings();
    ChangeListModeMemory memory = NewMemory(settings, new ScriptedDialogService());

    // When
    await memory.Note(ChangeListViewMode.Compact);

    // Then
    Assert.Equal(ChangeListViewMode.Compact, memory.Last);
    Assert.Equal(ChangeListViewMode.Compact, settings.Mode);
  }

  [Fact]
  public async Task FailedReadOrWrite_ShowsErrorAndKeepsMode()
  {
    // Given
    FakeMachineSettings settings = new FakeMachineSettings();
    settings.Mode = ChangeListViewMode.Structured;
    settings.FailNextReadWith(new IOException("Can't read the settings."));
    settings.FailNextWriteWith(new UnauthorizedAccessException("Can't write the settings."));
    ScriptedDialogService dialogs = new ScriptedDialogService();
    ChangeListModeMemory memory = NewMemory(settings, dialogs);

    // When
    await memory.Load();
    ChangeListViewMode afterFailedRead = memory.Last;
    await memory.Note(ChangeListViewMode.Compact);

    // Then
    Assert.Equal(ChangeListViewMode.Minimal, afterFailedRead);
    Assert.Equal(ChangeListViewMode.Compact, memory.Last);
    Assert.Equal(ChangeListViewMode.Structured, settings.Mode);
    Assert.Equal(new[] { "Can't read the settings.", "Can't write the settings." }, dialogs.ErrorsShown);
  }

  /// <summary>Makes a mode memory over the given settings that writes at once and shows errors in the given dialogs.</summary>
  internal static ChangeListModeMemory NewMemory(FakeMachineSettings settings, ScriptedDialogService dialogs)
  {
    return new ChangeListModeMemory(settings, dialogs, new InlineBackgroundRunner());
  }
}
