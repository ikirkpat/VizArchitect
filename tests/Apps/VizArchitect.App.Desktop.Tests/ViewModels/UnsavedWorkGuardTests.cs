using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class UnsavedWorkGuardTests
{
  [Fact]
  public async Task ConfirmLeave_WithNoSystemOrNothingPending_GoesAheadWithoutAsking()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    UnsavedWorkGuard guard = new UnsavedWorkGuard(dialogs, () => Task.FromResult(true));
    FakeOpenSystem savedSystem = NewOpenSystem(false);

    // When
    bool canLeaveNoSystem = await guard.ConfirmLeave(null);
    bool canLeaveSavedSystem = await guard.ConfirmLeave(savedSystem);

    // Then
    Assert.True(canLeaveNoSystem);
    Assert.True(canLeaveSavedSystem);
    Assert.Equal(0, dialogs.UnsavedQuestionsAsked);
  }

  [Fact]
  public async Task ConfirmLeave_Discard_GoesAhead()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerUnsaved(UnsavedChoice.Discard);
    UnsavedWorkGuard guard = new UnsavedWorkGuard(dialogs, () => Task.FromResult(true));

    // When
    bool canLeave = await guard.ConfirmLeave(NewOpenSystem(true));

    // Then
    Assert.True(canLeave);
    Assert.Equal(1, dialogs.UnsavedQuestionsAsked);
  }

  [Fact]
  public async Task ConfirmLeave_Cancel_Stays()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerUnsaved(UnsavedChoice.Cancel);
    UnsavedWorkGuard guard = new UnsavedWorkGuard(dialogs, () => Task.FromResult(true));

    // When
    bool canLeave = await guard.ConfirmLeave(NewOpenSystem(true));

    // Then
    Assert.False(canLeave);
  }

  [Theory]
  [InlineData(true)]
  [InlineData(false)]
  public async Task ConfirmLeave_Save_GoesAheadOnlyIfTheSaveFinishes(bool doesSaveFinish)
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerUnsaved(UnsavedChoice.Save);
    int timesSaved = 0;
    UnsavedWorkGuard guard = new UnsavedWorkGuard(dialogs, () =>
    {
      timesSaved++;
      return Task.FromResult(doesSaveFinish);
    });

    // When
    bool canLeave = await guard.ConfirmLeave(NewOpenSystem(true));

    // Then
    Assert.Equal(1, timesSaved);
    Assert.Equal(doesSaveFinish, canLeave);
  }

  private static FakeOpenSystem NewOpenSystem(bool hasUnsavedChanges)
  {
    SystemDto system = new SystemDto(ItemId.Parse("shop"), "Shop", null, null, null, Array.Empty<ComponentDto>(), Array.Empty<IntegrationDto>(), Array.Empty<ExternalSystemDto>(), Array.Empty<ExternalPackageDto>(), CodeGrouping.Namespace);
    return new FakeOpenSystem(system, "/systems/shop", hasUnsavedChanges);
  }
}
