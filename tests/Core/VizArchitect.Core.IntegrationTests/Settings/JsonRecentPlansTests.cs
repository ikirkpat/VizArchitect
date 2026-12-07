using VizArchitect.Core.Settings;

namespace VizArchitect.Core.IntegrationTests.Settings;

public class JsonRecentPlansTests
{
  [Fact]
  public async Task Note_KeepsTheTenNewestPerSystem()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string systemFile = temp.PathOf(Path.Combine("shop", "shop.vas"));
    string otherSystemFile = temp.PathOf(Path.Combine("bank", "bank.vas"));
    JsonRecentPlans recentPlans = new JsonRecentPlans(temp.PathOf("recent-plans.json"));
    await recentPlans.Note(otherSystemFile, temp.PathOf("bank-plan.vap"));
    for (int number = 1; number <= 11; number++)
    {
      await recentPlans.Note(systemFile, temp.PathOf($"plan-{number}.vap"));
    }

    // When
    IReadOnlyList<string> recent = await new JsonRecentPlans(temp.PathOf("recent-plans.json")).For(systemFile);

    // Then
    Assert.Equal(JsonRecentPlans.MaxPerSystem, recent.Count);
    Assert.Equal(temp.PathOf("plan-11.vap"), recent[0]);
    Assert.Equal(temp.PathOf("plan-2.vap"), recent[^1]);
    Assert.Equal(new[] { temp.PathOf("bank-plan.vap") }, await recentPlans.For(otherSystemFile));
  }

  [Fact]
  public async Task Note_AFileAlreadyListed_MovesItToTheFront()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string systemFile = temp.PathOf("shop.vas");
    JsonRecentPlans recentPlans = new JsonRecentPlans(temp.PathOf("recent-plans.json"));
    await recentPlans.Note(systemFile, temp.PathOf("first.vap"));
    await recentPlans.Note(systemFile, temp.PathOf("second.vap"));

    // When
    await recentPlans.Note(systemFile, temp.PathOf("first.vap"));

    // Then
    string[] expected = { temp.PathOf("first.vap"), temp.PathOf("second.vap") };
    Assert.Equal(expected, await recentPlans.For(systemFile));
  }

  [Fact]
  public async Task For_AMissingSettingsFile_IsEmpty()
  {
    // Given
    using TempFolder temp = new TempFolder();
    JsonRecentPlans recentPlans = new JsonRecentPlans(temp.PathOf(Path.Combine("settings", "recent-plans.json")));

    // When
    IReadOnlyList<string> recent = await recentPlans.For(temp.PathOf("shop.vas"));

    // Then
    Assert.Empty(recent);
  }

  [Fact]
  public async Task Forget_RemovesTheFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string systemFile = temp.PathOf("shop.vas");
    JsonRecentPlans recentPlans = new JsonRecentPlans(temp.PathOf("recent-plans.json"));
    await recentPlans.Note(systemFile, temp.PathOf("first.vap"));
    await recentPlans.Note(systemFile, temp.PathOf("second.vap"));

    // When
    await recentPlans.Forget(systemFile, temp.PathOf("first.vap"));

    // Then
    Assert.Equal(new[] { temp.PathOf("second.vap") }, await recentPlans.For(systemFile));
  }
}
