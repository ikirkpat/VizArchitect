using System.Text.Json;
using System.Text.RegularExpressions;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Fakes;

namespace VizArchitect.App.Cli.Tests.Commands;

public class DescribeCommandTests
{
  private const string EmptyResult = "{}";

  [Fact]
  public async Task Describe_ListsEveryCommandWithItsArgumentsOptionsAndResult()
  {
    // Given
    CliRun run = new CliRun(new FakeSystemSessions());

    // When
    CliAnswer answer = await run.Run("describe");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    List<JsonElement> commands = answer.Result.GetProperty("commands").EnumerateArray().ToList();
    JsonElement describe = commands.Single(command => command.GetProperty("path").GetString() == "describe");
    Assert.False(string.IsNullOrWhiteSpace(describe.GetProperty("description").GetString()));
    Assert.Empty(describe.GetProperty("arguments").EnumerateArray());
    List<string?> optionNames = describe.GetProperty("options").EnumerateArray()
      .Select(option => option.GetProperty("name").GetString())
      .ToList();
    Assert.Contains("--system", optionNames);
    Assert.DoesNotContain("--folder", optionNames);
    Assert.Contains("--text", optionNames);
    Assert.All(commands, command => Assert.False(string.IsNullOrWhiteSpace(command.GetProperty("result").GetString())));
  }

  [Fact]
  public async Task Describe_GivesEachCommandsResultFieldsWithTheirMeanings()
  {
    // Given
    CliRun run = new CliRun(new FakeSystemSessions());

    // When
    CliAnswer answer = await run.Run("describe");

    // Then
    List<JsonElement> commands = answer.Result.GetProperty("commands").EnumerateArray().ToList();
    List<JsonElement> commandsWithAResult = commands
      .Where(command => command.GetProperty("result").GetString() != EmptyResult)
      .ToList();

    Assert.All(commandsWithAResult, command =>
    {
      List<JsonElement> fields = command.GetProperty("resultFields").EnumerateArray().ToList();
      Assert.NotEmpty(fields);
      Assert.All(fields, field =>
      {
        Assert.False(string.IsNullOrWhiteSpace(field.GetProperty("name").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(field.GetProperty("meaning").GetString()));
      });
    });

    List<string?> componentAddFields = FieldNamesOf(CommandAt(commands, "component add"));
    Assert.Contains("component", componentAddFields);
  }

  [Fact]
  public async Task Describe_CoversPlanOptionsPlanIdPlanStatusAndTheNewVerbs()
  {
    // Given
    CliRun run = new CliRun(new FakeSystemSessions());

    // When
    CliAnswer answer = await run.Run("describe");

    // Then
    List<JsonElement> commands = answer.Result.GetProperty("commands").EnumerateArray().ToList();
    JsonElement componentAdd = CommandAt(commands, "component add");
    List<JsonElement> options = componentAdd.GetProperty("options").EnumerateArray().ToList();
    JsonElement plan = options.Single(option => option.GetProperty("name").GetString() == "--plan");
    Assert.Contains("VIZARCHITECT_PLAN", plan.GetProperty("description").GetString());
    Assert.Contains(options, option => option.GetProperty("name").GetString() == "--no-plan");
    List<string?> planFields = answer.Result.GetProperty("planFields").EnumerateArray()
      .Select(field => field.GetProperty("name").GetString())
      .ToList();
    Assert.Equal(new[] { "planId", "planFile", "planStatus", "planProblem" }, planFields);
    List<string?> paths = commands.Select(command => command.GetProperty("path").GetString()).ToList();
    string[] newVerbs =
    {
      "plan revert", "component revert", "build-unit revert", "build-unit move", "external-system revert", "link revert",
      "code kinds", "code add", "code edit", "code move", "code remove", "code revert",
      "package add", "package edit", "package remove", "package revert",
      "package-group join", "package-group leave",
    };
    Assert.All(newVerbs, verb => Assert.Contains(verb, paths));
  }

  [Fact]
  public async Task Describe_ListsTheRegionGroup()
  {
    // Given
    CliRun run = new CliRun(new FakeSystemSessions());

    // When
    CliAnswer answer = await run.Run("describe");

    // Then
    List<JsonElement> commands = answer.Result.GetProperty("commands").EnumerateArray().ToList();
    List<string?> paths = commands.Select(command => command.GetProperty("path").GetString()).ToList();
    Assert.All(new[] { "region list", "region show", "region add" }, path => Assert.Contains(path, paths));
    JsonElement add = CommandAt(commands, "region add");
    string[] addOptions = { "--name", "--description", "--shape", "--hollow", "--color", "--parent", "--level", "--session" };
    Assert.All(addOptions, option => Assert.Contains(option, OptionNamesOf(add)));
    Assert.Contains("region.levels.middleWidth", FieldNamesOf(add));
  }

  [Fact]
  public async Task Describe_PackageGroupShow_CanFailWithARule()
  {
    // Given
    CliRun run = new CliRun(new FakeSystemSessions());

    // When
    CliAnswer answer = await run.Run("describe");

    // Then
    List<JsonElement> commands = answer.Result.GetProperty("commands").EnumerateArray().ToList();
    List<string?> kinds = CommandAt(commands, "package-group show").GetProperty("failures")
      .EnumerateArray()
      .Select(failure => failure.GetProperty("kind").GetString())
      .ToList();
    Assert.Contains("rule", kinds);
  }

  [Fact]
  public async Task Describe_SystemShowResultFields_IncludeWhereCodeArtifactsAreSaved()
  {
    // Given
    CliRun run = new CliRun(new FakeSystemSessions());

    // When
    CliAnswer answer = await run.Run("describe");

    // Then
    List<JsonElement> commands = answer.Result.GetProperty("commands").EnumerateArray().ToList();
    List<string?> systemShowFields = FieldNamesOf(CommandAt(commands, "system show"));
    Assert.Contains("codeArtifacts", systemShowFields);
    Assert.Contains("codeArtifactsFolder", systemShowFields);
  }

  [Fact]
  public async Task Describe_MapShowResultFields_IncludeEachBoxsCode()
  {
    // Given
    CliRun run = new CliRun(new FakeSystemSessions());

    // When
    CliAnswer answer = await run.Run("describe");

    // Then
    List<JsonElement> commands = answer.Result.GetProperty("commands").EnumerateArray().ToList();
    List<string?> mapShowFields = FieldNamesOf(CommandAt(commands, "map show"));
    Assert.Contains("boxes.code", mapShowFields);
    Assert.Contains("boxes.code.file", mapShowFields);
    Assert.Contains("boxes.code.path", mapShowFields);
    Assert.Contains("boxes.code.line", mapShowFields);
    Assert.Contains("boxes.code.problem", mapShowFields);
  }

  [Fact]
  public async Task Describe_MapShowAndFlowShow_ListDiffsOnlyAndHasLeftOutNeighbours()
  {
    // Given
    CliRun run = new CliRun(new FakeSystemSessions());

    // When
    CliAnswer answer = await run.Run("describe");

    // Then
    List<JsonElement> commands = answer.Result.GetProperty("commands").EnumerateArray().ToList();
    JsonElement mapShow = CommandAt(commands, "map show");
    JsonElement flowShow = CommandAt(commands, "flow show");
    Assert.Contains("--diffs-only", OptionNamesOf(mapShow));
    Assert.Contains("--diffs-only", OptionNamesOf(flowShow));
    Assert.Contains("boxes.hasLeftOutNeighbors", FieldNamesOf(mapShow));
    Assert.Contains("root.hasLeftOutNeighbors", FieldNamesOf(flowShow));
    Assert.Contains("rule", FailureKindsOf(mapShow));
  }

  [Fact]
  public async Task Describe_ResultFieldsAreFieldsOfTheResultShape()
  {
    // Given
    CliRun run = new CliRun(new FakeSystemSessions());

    // When
    CliAnswer answer = await run.Run("describe");

    // Then
    List<JsonElement> commands = answer.Result.GetProperty("commands").EnumerateArray().ToList();
    Assert.All(commands, command =>
    {
      string result = command.GetProperty("result").GetString() ?? string.Empty;
      IEnumerable<string> pathParts = FieldNamesOf(command)
        .SelectMany(name => (name ?? string.Empty).Split('.'));

      Assert.All(pathParts, part => Assert.Matches($@"\b{Regex.Escape(part)}\b", result));
    });
  }

  [Fact]
  public async Task Describe_GivesEachCommandsFailures()
  {
    // Given
    CliRun run = new CliRun(new FakeSystemSessions());

    // When
    CliAnswer answer = await run.Run("describe");

    // Then
    List<JsonElement> commands = answer.Result.GetProperty("commands").EnumerateArray().ToList();
    Assert.All(commands, command => Assert.All(command.GetProperty("failures").EnumerateArray(), failure =>
    {
      Assert.False(string.IsNullOrWhiteSpace(failure.GetProperty("when").GetString()));
    }));

    List<string?> componentAddKinds = FailureKindsOf(CommandAt(commands, "component add"));
    Assert.Equivalent(new[] { ErrorKinds.Usage, ErrorKinds.Folder, ErrorKinds.Disk, ErrorKinds.Rule, ErrorKinds.Locked }, componentAddKinds);

    List<string?> componentListKinds = FailureKindsOf(CommandAt(commands, "component list"));
    Assert.Equivalent(new[] { ErrorKinds.Usage, ErrorKinds.Folder, ErrorKinds.Disk }, componentListKinds);

    List<string?> describeKinds = FailureKindsOf(CommandAt(commands, "describe"));
    Assert.Equivalent(new[] { ErrorKinds.Usage, ErrorKinds.Disk }, describeKinds);

    List<string?> manKinds = FailureKindsOf(CommandAt(commands, "man"));
    Assert.Equivalent(new[] { ErrorKinds.Usage, ErrorKinds.Disk }, manKinds);
  }

  [Fact]
  public async Task Describe_SaysWhereTheDocsAre()
  {
    // Given
    CliRun run = new CliRun(new FakeSystemSessions(), docsFolder: "/opt/vizarchitect/docs");

    // When
    CliAnswer answer = await run.Run("describe");

    // Then
    JsonElement docs = answer.Result.GetProperty("docs");
    Assert.Equal("man vizarchitect", docs.GetProperty("manPage").GetString());
    Assert.Equal("/opt/vizarchitect/docs", docs.GetProperty("folder").GetString());
  }

  [Theory]
  [InlineData("plan list", "id title file recent", "usage folder disk")]
  [InlineData("plan show", "id title description links createdAt updatedAt file recent changes", "usage folder disk rule")]
  [InlineData("plan start", "id title description links createdAt updatedAt file recent changes", "usage folder disk rule locked")]
  [InlineData("plan edit", "id title description links createdAt updatedAt file recent changes", "usage folder disk rule locked")]
  [InlineData("plan remove", "id file", "usage folder disk rule locked")]
  [InlineData("plan revert", "id title description links createdAt updatedAt file recent changes", "usage folder disk rule locked")]
  [InlineData("plan copy", "id title file systemFile", "usage folder disk rule")]
  public async Task Describe_ListsThePlanGroup(string path, string fields, string failures)
  {
    // Given
    CliRun run = new CliRun(new FakeSystemSessions());

    // When
    CliAnswer answer = await run.Run("describe");

    // Then
    List<JsonElement> commands = answer.Result.GetProperty("commands").EnumerateArray().ToList();
    JsonElement command = CommandAt(commands, path);
    List<string?> kinds = command.GetProperty("failures")
      .EnumerateArray()
      .Select(failure => failure.GetProperty("kind").GetString())
      .ToList();
    Assert.Equal(fields.Split(' '), FieldNamesOf(command));
    Assert.Equal(failures.Split(' '), kinds);
  }

  private static JsonElement CommandAt(List<JsonElement> commands, string path)
  {
    return commands.Single(command => command.GetProperty("path").GetString() == path);
  }

  private static List<string?> OptionNamesOf(JsonElement command)
  {
    return command.GetProperty("options").EnumerateArray()
      .Select(option => option.GetProperty("name").GetString())
      .ToList();
  }

  private static List<string?> FieldNamesOf(JsonElement command)
  {
    return command.GetProperty("resultFields").EnumerateArray()
      .Select(field => field.GetProperty("name").GetString())
      .ToList();
  }

  private static List<string?> FailureKindsOf(JsonElement command)
  {
    return command.GetProperty("failures").EnumerateArray()
      .Select(failure => failure.GetProperty("kind").GetString())
      .ToList();
  }
}
