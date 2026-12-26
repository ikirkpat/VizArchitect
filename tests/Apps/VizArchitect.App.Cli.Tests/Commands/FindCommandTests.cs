using System.Text.Json;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Tests.Commands;

public class FindCommandTests
{
  [Fact]
  public async Task Find_WithGroupingFolder_PlacesInFolders()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    await run.Run("find", "order", "--grouping", "folder");

    // Then
    FindRequest request = Assert.Single(openSystem.FindRequests);
    Assert.Equal(CodeGrouping.Folder, request.Grouping);
  }

  [Fact]
  public async Task Find_PassesScopeAndEverywhere_AndPrintsItemsBestFirst()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CodeScopeRef core = CodeScopeRef.ForComponent(SampleSystem.CoreId);
    FoundItemDto best = new FoundItemDto("Orders", "namespace", new[] { "Core", "API" }, FoundPlace.InsideCurrentLevel, core, null, null);
    FoundItemDto next = new FoundItemDto("OrderLine", "class", new[] { "Billing" }, FoundPlace.ElsewhereInSystem, null, null, null);
    openSystem.ScriptFind(best, next);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("find", "order", "--scope", "component:core", "--everywhere");

    // Then
    FindRequest request = Assert.Single(openSystem.FindRequests);
    Assert.Equal(new FindRequest("order", core, true, ShowsRegions: true), request);
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    List<JsonElement> items = answer.Result.GetProperty("items").EnumerateArray().ToList();
    Assert.Equal(new[] { "Orders", "OrderLine" }, items.Select(item => item.GetProperty("name").GetString()));
    Assert.Equal("insideCurrentLevel", items[0].GetProperty("place").GetString());
    Assert.Equal("component:core", items[0].GetProperty("level").GetString());
    Assert.Equal(new[] { "Core", "API" }, items[0].GetProperty("context").EnumerateArray().Select(part => part.GetString()));
  }

  [Fact]
  public async Task Find_FindsARegion()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CodeBoxRef domain = CodeBoxRef.ForOwner(CodeOwnerRef.ForRegion(ItemId.Parse("domain")));
    openSystem.ScriptFind(new FoundItemDto("Domain", "«region»", Array.Empty<string>(), FoundPlace.CurrentLevel, null, null, domain));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("find", "domain");

    // Then
    Assert.True(Assert.Single(openSystem.FindRequests).ShowsRegions);
    JsonElement item = Assert.Single(answer.Result.GetProperty("items").EnumerateArray());
    Assert.Equal("Domain", item.GetProperty("name").GetString());
    Assert.Equal("«region»", item.GetProperty("kind").GetString());
  }
}
