using VizArchitect.Core.Planning.Feedback;
using VizArchitect.Core.Storage;

namespace VizArchitect.Core.IntegrationTests.Storage;

public class PlanFileRetryTests
{
  [Fact]
  public async Task Update_FileChangedBetweenReadAndWrite_RetriesOnTheNewContent()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string planFile = await JsonPlanNoteStoreTests.SavedPlan(temp);
    bool hasOtherAppWritten = false;
    async Task OtherAppWritesOnce()
    {
      if (hasOtherAppWritten)
      {
        return;
      }

      hasOtherAppWritten = true;
      JsonPlanNoteStore otherApp = new JsonPlanNoteStore();
      await otherApp.Update(planFile, threads => threads.Start(JsonPlanNoteStoreTests.OnOrders, "From the other app", JsonPlanNoteStoreTests.Ian, JsonPlanNoteStoreTests.Ten));
    }

    JsonPlanNoteStore store = new JsonPlanNoteStore(new PlanFileRetry(OtherAppWritesOnce));

    // When
    await store.Update(planFile, threads => threads.Start(JsonPlanNoteStoreTests.OnOrders, "Mine", JsonPlanNoteStoreTests.Ian, JsonPlanNoteStoreTests.Ten));

    // Then
    PlanThreads read = await new JsonPlanNoteStore().ThreadsIn(planFile);
    Assert.Equal(new[] { "From the other app", "Mine" }, read.All.Select(thread => thread.Comment.Text));
  }

  [Fact]
  public async Task Update_FileKeepsChanging_FailsAfterFiveTriesWithIOException()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string planFile = await JsonPlanNoteStoreTests.SavedPlan(temp);
    int tries = 0;
    async Task OtherAppKeepsWriting()
    {
      tries++;
      await File.AppendAllTextAsync(planFile, " ");
    }

    JsonPlanNoteStore store = new JsonPlanNoteStore(new PlanFileRetry(OtherAppKeepsWriting));

    // When
    Task Update() => store.Update(planFile, threads => threads.Start(JsonPlanNoteStoreTests.OnOrders, "Mine", JsonPlanNoteStoreTests.Ian, JsonPlanNoteStoreTests.Ten));

    // Then
    IOException refusal = await Assert.ThrowsAsync<IOException>(Update);
    Assert.Equal("add-payments.vap is being written by another app; try again.", refusal.Message);
    Assert.Equal(5, tries);
  }

  [Fact]
  public async Task Update_WritesThroughSafeFileWriter()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string planFile = await JsonPlanNoteStoreTests.SavedPlan(temp);
    JsonPlanNoteStore store = new JsonPlanNoteStore();

    // When
    await store.Update(planFile, threads => threads.Start(JsonPlanNoteStoreTests.OnOrders, "Mine", JsonPlanNoteStoreTests.Ian, JsonPlanNoteStoreTests.Ten));

    // Then
    Assert.False(File.Exists(planFile + SafeFileWriter.TemporarySuffix));
    Assert.Single((await store.ThreadsIn(planFile)).All);
  }
}
