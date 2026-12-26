using System.Text.Json;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Tests.Commands;

public class RegionCommandsTests
{
  private static readonly ItemId BackEndId = ItemId.Parse("back-end");
  private static readonly ItemId DomainId = ItemId.Parse("domain");

  [Fact]
  public async Task Add_PrintsTheRegionWithItsPickedColor()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    RegionColor picked = RegionColor.Parse("#AEC6F6");
    openSystem.SuggestedRegionColor = picked;
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("region", "add", "back-end", "--name", "Back end", "--shape", "hexagon", "--hollow", "--level", "component:core");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new[] { nameof(IOpenSystem.AddRegion), nameof(IOpenSystem.Save) }, openSystem.Calls);
    Assert.Equal(CodeScopeRef.ForComponent(SampleSystem.CoreId), Assert.Single(openSystem.RegionLevels));
    JsonElement region = answer.Result.GetProperty("region");
    Assert.Equal("back-end", region.GetProperty("id").GetString());
    Assert.Equal("Back end", region.GetProperty("name").GetString());
    Assert.Equal("hexagon", region.GetProperty("shape").GetString());
    Assert.True(region.GetProperty("hollow").GetBoolean());
    Assert.Equal(picked.Value, region.GetProperty("color").GetString());
  }

  [Fact]
  public async Task Add_WithOnlyAName_IsASolidRectangleOnTheSystemLevel()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("region", "add", "back-end", "--name", "Back end");

    // Then
    Assert.Equal(CodeScopeRef.ForSystem(), Assert.Single(openSystem.RegionLevels));
    JsonElement region = answer.Result.GetProperty("region");
    Assert.Equal("rectangle", region.GetProperty("shape").GetString());
    Assert.False(region.GetProperty("hollow").GetBoolean());
  }

  [Fact]
  public async Task List_AndShow_PrintEveryField()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    StartWithNestedRegions(openSystem);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer list = await run.Run("region", "list");
    CliAnswer show = await run.Run("region", "show", "back-end");

    // Then
    List<JsonElement> regions = list.Result.GetProperty("regions").EnumerateArray().ToList();
    Assert.Equal(new[] { "back-end", "domain" }, regions.Select(region => region.GetProperty("id").GetString()));
    Assert.Equal("back-end", regions[1].GetProperty("parent").GetString());

    JsonElement backEnd = show.Result.GetProperty("region");
    Assert.True(JsonElement.DeepEquals(regions[0], backEnd));
    Assert.Equal("Server code", backEnd.GetProperty("description").GetString());
    Assert.Equal("oval", backEnd.GetProperty("shape").GetString());
    Assert.True(backEnd.GetProperty("hollow").GetBoolean());
    Assert.Equal("#F4A6A6", backEnd.GetProperty("color").GetString());
    Assert.False(backEnd.GetProperty("isSubRegion").GetBoolean());
    Assert.Equal("edge", backEnd.GetProperty("surroundedBy").GetString());
    Assert.Equal("middle", backEnd.GetProperty("middle").GetString());
    Assert.Equal(new[] { "domain" }, backEnd.GetProperty("regions").EnumerateArray().Select(id => id.GetString()));

    JsonElement node = Assert.Single(backEnd.GetProperty("nodes").EnumerateArray());
    Assert.Equal("build-unit:core/api", node.GetProperty("box").GetString());
    Assert.Equal("API", node.GetProperty("name").GetString());
    Assert.True(node.GetProperty("isOnThisMachine").GetBoolean());

    JsonElement level = Assert.Single(backEnd.GetProperty("levels").EnumerateArray());
    Assert.Equal("world", level.GetProperty("level").GetString());
    Assert.Equal(10, level.GetProperty("x").GetDouble());
    Assert.Equal(20, level.GetProperty("y").GetDouble());
    Assert.Equal(45, level.GetProperty("rotation").GetDouble());
    Assert.Equal(300, level.GetProperty("width").GetDouble());
    Assert.Equal(200, level.GetProperty("height").GetDouble());
    Assert.Equal(100, level.GetProperty("middleWidth").GetDouble());
    Assert.Equal(50, level.GetProperty("middleHeight").GetDouble());
    Assert.Equal(2, level.GetProperty("order").GetInt32());
    Assert.Equal(0.5, level.GetProperty("share").GetDouble());

    JsonElement link = Assert.Single(backEnd.GetProperty("links").EnumerateArray());
    Assert.Equal("region:back-end", link.GetProperty("source").GetString());
    Assert.Equal("region:domain", link.GetProperty("target").GetString());
  }

  [Fact]
  public async Task Place_AndTakeOut_ReportDroppedPlacements()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    StartWithNestedRegions(openSystem);
    CodeBoxRef core = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(SampleSystem.CoreId));
    CodeBoxRef api = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(SampleSystem.CoreId, SampleSystem.ApiId));
    PlacementDto dropped = new PlacementDto(api, "Api", "«project»", BackEndId, "Back end", true);
    IntegrationDto link = openSystem.Current.Integrations.First(integration => integration.Link.Source.Kind == ItemKind.Region);
    openSystem.MoveToRegionCheck = new MoveToRegionCheckDto(null, new[] { dropped }, new[] { link });
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer placed = await run.Run("region", "place", "domain", "component:core");
    IReadOnlyList<CodeBoxRef> nodesPlaced = openSystem.Current.Regions.Single(region => region.Id == DomainId).Placements.Select(placement => placement.Node).ToList();
    CliAnswer takenOut = await run.Run("region", "take-out", "component:core");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, placed.ExitCode);
    Assert.Contains(core, nodesPlaced);
    Assert.Equal("domain", placed.Result.GetProperty("region").GetProperty("id").GetString());
    JsonElement report = placed.Result.GetProperty("dropped");
    JsonElement placement = Assert.Single(report.GetProperty("placements").EnumerateArray());
    Assert.Equal("build-unit:core/api", placement.GetProperty("box").GetString());
    Assert.Equal("Api", placement.GetProperty("name").GetString());
    Assert.Equal("back-end", placement.GetProperty("region").GetString());
    Assert.Equal("region:back-end", Assert.Single(report.GetProperty("links").EnumerateArray()).GetProperty("source").GetString());
    Assert.Equal(AnswerWriter.OkExitCode, takenOut.ExitCode);
    Assert.Empty(takenOut.Result.EnumerateObject());
    Assert.DoesNotContain(openSystem.Current.Regions, region => region.Placements.Any(node => node.Node == core));
  }

  [Fact]
  public async Task Arrange_KeepsFieldsLeftOut()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    StartWithNestedRegions(openSystem);
    openSystem.StartWithRegions(openSystem.Current.Regions.Select(region => region with { SurroundedById = null }).ToArray());
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer turned = await run.Run("region", "arrange", "back-end", "--level", "world", "--rotation", "90", "--width", "500", "--height", "400");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, turned.ExitCode);
    RegionPlaceDto place = Assert.Single(Assert.Single(openSystem.Arrangements));
    Assert.Equal(new RegionPlaceDto(BackEndId, new RegionArrangementDto(10, 20, 90, 500, 400, 100, 50, 0.5)), place);
    Assert.Equal(90, Assert.Single(turned.Result.GetProperty("region").GetProperty("levels").EnumerateArray()).GetProperty("rotation").GetDouble());
    Assert.Empty(turned.Result.GetProperty("dropped").GetProperty("surroundings").EnumerateArray());
  }

  [Theory]
  [InlineData("--x", "10")]
  [InlineData("--height", "10")]
  [InlineData("--middle-width", "10")]
  public async Task Arrange_WithXAndNoY_FailsAsUsage(string option, string value)
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    StartWithNestedRegions(openSystem);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("region", "arrange", "back-end", "--level", "world", option, value);

    // Then
    Assert.Equal(AnswerWriter.UsageExitCode, answer.ExitCode);
    Assert.Empty(openSystem.Arrangements);
  }

  [Fact]
  public async Task Arrange_WithNothingToChange_FailsAsUsage()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    StartWithNestedRegions(SampleSystem.PutIn(sessions));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("region", "arrange", "back-end", "--level", "world");

    // Then
    Assert.Equal(AnswerWriter.UsageExitCode, answer.ExitCode);
  }

  [Fact]
  public async Task Arrange_WithReset_ClearsTheLevel()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    StartWithNestedRegions(openSystem);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("region", "arrange", "back-end", "--level", "world", "--reset");
    CliAnswer mixed = await run.Run("region", "arrange", "back-end", "--level", "world", "--reset", "--rotation", "90");
    CliAnswer reordered = await run.Run("region", "arrange", "back-end", "--level", "world", "--reset", "--after", "");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Empty(answer.Result.GetProperty("region").GetProperty("levels").EnumerateArray());
    Assert.Equal(new[] { nameof(IOpenSystem.ResetRegions), nameof(IOpenSystem.Save) }, openSystem.Calls);
    Assert.Equal(AnswerWriter.UsageExitCode, mixed.ExitCode);
    Assert.Equal(AnswerWriter.UsageExitCode, reordered.ExitCode);
  }

  [Fact]
  public async Task Arrange_ASurroundedRegionsPosition_ReportsItLeftTheMiddle()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    StartWithNestedRegions(openSystem);
    CodeScopeRef world = CodeScopeRef.ForWorld();
    RegionPlacementOnLevelDto shared = new RegionPlacementOnLevelDto(world, new RegionArrangementDto(MiddleWidth: 120, MiddleHeight: 80), null);
    openSystem.StartWithRegions(
      openSystem.Current.Regions[0] with { SurroundedById = null, MiddleRegionId = DomainId, Levels = new[] { shared } },
      openSystem.Current.Regions[1] with { SurroundedById = BackEndId, ParentId = null });
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("region", "arrange", "domain", "--level", "world", "--x", "700", "--y", "-40");

    // Then
    RegionPlaceDto place = Assert.Single(Assert.Single(openSystem.Arrangements));
    Assert.Equal(new RegionArrangementDto(X: 700, Y: -40, Width: 120, Height: 80), place.Arrangement);
    JsonElement surrounding = Assert.Single(answer.Result.GetProperty("dropped").GetProperty("surroundings").EnumerateArray());
    Assert.Equal("back-end", surrounding.GetProperty("outer").GetString());
    Assert.Equal("domain", surrounding.GetProperty("inner").GetString());
  }

  [Fact]
  public async Task Arrange_WithAfter_Reorders()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    StartWithNestedRegions(openSystem);
    CliRun run = new CliRun(sessions);
    await run.Run("region", "add", "ports", "--name", "Ports", "--parent", "back-end", "--sub-region");
    await run.Run("region", "add", "adapters", "--name", "Adapters", "--parent", "back-end", "--sub-region");

    // When
    CliAnswer later = await run.Run("region", "arrange", "ports", "--level", "system", "--after", "adapters");
    CliAnswer first = await run.Run("region", "arrange", "adapters", "--level", "system", "--share", "0.25", "--after", "");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, later.ExitCode);
    Assert.Equal(AnswerWriter.OkExitCode, first.ExitCode);
    Assert.Equal(new[] { (ItemId.Parse("ports"), ItemId.Parse("adapters")), (ItemId.Parse("adapters"), (ItemId?)null) }, openSystem.SubRegionMoves);
    Assert.Equal(new RegionArrangementDto(Share: 0.25), Assert.Single(Assert.Single(openSystem.Arrangements)).Arrangement);
  }

  [Fact]
  public async Task Add_WithMiddleOf_PutsItInTheMiddle()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);
    await run.Run("region", "add", "ring", "--name", "Ring", "--hollow");

    // When
    CliAnswer core = await run.Run("region", "add", "core", "--name", "Core", "--middle-of", "ring");
    CliAnswer ring = await run.Run("region", "show", "ring");

    // Then
    Assert.Equal("ring", core.Result.GetProperty("region").GetProperty("surroundedBy").GetString());
    Assert.Equal("core", ring.Result.GetProperty("region").GetProperty("middle").GetString());
  }

  [Fact]
  public async Task Add_WithMiddleOfAndParent_FailsAsUsage()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("region", "add", "core", "--name", "Core", "--middle-of", "ring", "--parent", "edge");

    // Then
    Assert.Equal(AnswerWriter.UsageExitCode, answer.ExitCode);
    Assert.Empty(openSystem.Calls);
  }

  [Fact]
  public async Task Add_WithSubRegion_PrintsItsOrder()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    StartWithNestedRegions(SampleSystem.PutIn(sessions));
    CliRun run = new CliRun(sessions);

    // When
    await run.Run("region", "add", "ports", "--name", "Ports", "--parent", "back-end", "--sub-region");
    CliAnswer second = await run.Run("region", "add", "adapters", "--name", "Adapters", "--parent", "back-end", "--sub-region");

    // Then
    JsonElement region = second.Result.GetProperty("region");
    Assert.True(region.GetProperty("isSubRegion").GetBoolean());
    Assert.Equal("back-end", region.GetProperty("parent").GetString());
    Assert.Equal(2, Assert.Single(region.GetProperty("levels").EnumerateArray()).GetProperty("order").GetInt32());
  }

  [Theory]
  [InlineData("--parent", "back-end", "--shape", "circle")]
  [InlineData("--parent", "back-end", "--hollow", "true")]
  [InlineData("--name", "Ports", "--color", "#AABBCC")]
  public async Task Add_WithSubRegionAndShape_FailsAsUsage(params string[] others)
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);
    IEnumerable<string> name = others.Contains("--name") ? Array.Empty<string>() : new[] { "--name", "Ports" };

    // When
    CliAnswer answer = await run.Run(new[] { "region", "add", "ports", "--sub-region" }.Concat(name).Concat(others).ToArray());

    // Then
    Assert.Equal(AnswerWriter.UsageExitCode, answer.ExitCode);
    Assert.Empty(openSystem.Calls);
  }

  [Fact]
  public async Task ShareEqually_PrintsTheRegion()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    StartWithNestedRegions(openSystem);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("region", "share-equally", "back-end", "--level", "system");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal("back-end", answer.Result.GetProperty("region").GetProperty("id").GetString());
    Assert.Null(Assert.Single(openSystem.EqualShares));
  }

  [Fact]
  public async Task Edit_WithParentSubRegionOrMiddleOf_SavesAllOrNothing()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    StartWithNestedRegions(openSystem);
    CliRun run = new CliRun(sessions);
    await run.Run("region", "add", "ring", "--name", "Ring", "--hollow");
    await run.Run("region", "add", "ports", "--name", "Ports", "--description", "Ways in");

    // When
    CliAnswer fitted = await run.Run("region", "edit", "ports", "--parent", "back-end", "--sub-region", "--name", "Edges");
    CliAnswer surrounded = await run.Run("region", "edit", "ports", "--middle-of", "ring", "--new-id", "heart");
    int saves = openSystem.Calls.Count(call => call == nameof(IOpenSystem.Save));
    CliAnswer refused = await run.Run("region", "edit", "heart", "--middle-of", "", "--color", "not a color");
    CliAnswer mixed = await run.Run("region", "edit", "heart", "--middle-of", "", "--parent", "back-end");

    // Then
    JsonElement ports = fitted.Result.GetProperty("region");
    Assert.True(ports.GetProperty("isSubRegion").GetBoolean());
    Assert.Equal("back-end", ports.GetProperty("parent").GetString());
    Assert.Equal("Edges", ports.GetProperty("name").GetString());
    Assert.Equal("Ways in", ports.GetProperty("description").GetString());
    Assert.Equal("heart", surrounded.Result.GetProperty("region").GetProperty("id").GetString());
    Assert.Equal("ring", surrounded.Result.GetProperty("region").GetProperty("surroundedBy").GetString());
    Assert.Empty(surrounded.Result.GetProperty("dropped").GetProperty("surroundings").EnumerateArray());
    Assert.Equal(AnswerWriter.ErrorExitCode, refused.ExitCode);
    Assert.Equal(AnswerWriter.UsageExitCode, mixed.ExitCode);
    Assert.Equal(saves, openSystem.Calls.Count(call => call == nameof(IOpenSystem.Save)));
  }

  [Fact]
  public async Task Edit_MadeSolid_ReportsTheSurroundingThatEnded()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);
    await run.Run("region", "add", "ring", "--name", "Ring", "--hollow");
    await run.Run("region", "add", "core", "--name", "Core", "--middle-of", "ring");

    // When
    CliAnswer answer = await run.Run("region", "edit", "ring", "--hollow", "false", "--new-id", "disc");

    // Then
    Assert.False(answer.Result.GetProperty("region").GetProperty("hollow").GetBoolean());
    JsonElement ended = Assert.Single(answer.Result.GetProperty("dropped").GetProperty("surroundings").EnumerateArray());
    Assert.Equal("disc", ended.GetProperty("outer").GetString());
    Assert.Equal("core", ended.GetProperty("inner").GetString());
  }

  [Fact]
  public async Task Remove_ReportsRemovedRegionsAndLinksWithoutAsking()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    StartWithNestedRegions(openSystem);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("region", "remove", "back-end");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new[] { "back-end", "domain" }, answer.Result.GetProperty("removedRegions").EnumerateArray().Select(id => id.GetString()));
    Assert.Equal("region:back-end", Assert.Single(answer.Result.GetProperty("removedLinks").EnumerateArray()).GetProperty("source").GetString());
    Assert.Empty(openSystem.Current.Regions);
  }

  [Fact]
  public async Task Revert_WithNode_TakesBackOnlyThatPlacement()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutInWithAPlan(sessions);
    CliRun run = new CliRun(sessions);
    CodeBoxRef api = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(SampleSystem.CoreId, SampleSystem.ApiId));

    // When
    CliAnswer region = await run.Run("region", "revert", "back-end", "--plan", "add-payments");
    CliAnswer placement = await run.Run("region", "revert", "back-end", "--node", "build-unit:core/api", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, region.ExitCode);
    Assert.Equal(AnswerWriter.OkExitCode, placement.ExitCode);
    Assert.Equal(2, openSystem.PlanWrites.Count);
    Assert.Equal(new object?[] { PlanItemRef.ForRegion(BackEndId) }, openSystem.PlanWrites[0].Arguments);
    Assert.Equal(new object?[] { PlanItemRef.ForRegionPlacement(api) }, openSystem.PlanWrites[1].Arguments);
  }

  [Fact]
  public async Task Show_AnUnknownRegion_FailsWithRule()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("region", "show", "back-end");

    // Then
    Assert.Equal(AnswerWriter.ErrorExitCode, answer.ExitCode);
    Assert.Equal(ErrorKinds.Rule, answer.ErrorKind);
  }

  // "domain" is nested in "back-end", which holds the API and links to "domain".
  private static void StartWithNestedRegions(FakeOpenSystem openSystem)
  {
    CodeBoxRef api = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(SampleSystem.CoreId, SampleSystem.ApiId));
    PlacementDto placement = new PlacementDto(api, "API", "build unit", BackEndId, "Back end", true);
    RegionArrangementDto arrangement = new RegionArrangementDto(10, 20, 45, 300, 200, 100, 50, 0.5);
    RegionPlacementOnLevelDto level = new RegionPlacementOnLevelDto(CodeScopeRef.ForWorld(), arrangement, 2);

    RegionDto backEnd = new RegionDto(
      BackEndId,
      "Back end",
      "Server code",
      RegionShape.Oval,
      true,
      false,
      RegionColor.Parse("#F4A6A6"),
      null,
      ItemId.Parse("edge"),
      ItemId.Parse("middle"),
      new[] { placement },
      new[] { level });

    RegionDto domain = new RegionDto(
      DomainId,
      "Domain",
      null,
      RegionShape.Rectangle,
      false,
      false,
      RegionColor.Parse("#A8DDB5"),
      BackEndId,
      null,
      null,
      Array.Empty<PlacementDto>(),
      Array.Empty<RegionPlacementOnLevelDto>());

    openSystem.StartWithRegions(backEnd, domain);

    IntegrationRef link = new IntegrationRef(
      LinkEndRef.ForRegion(BackEndId),
      ItemId.Parse("dependency"),
      LinkEndRef.ForRegion(DomainId),
      ItemId.Parse("dependency"),
      ItemId.Parse("depends-on"));
    openSystem.StartWithIntegrations(new IntegrationDto(link, "depends on", false));
  }
}
