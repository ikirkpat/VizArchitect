using VizArchitect.App.Cli.Output;
using VizArchitect.App.Fakes;
using VizArchitect.Domain.Common;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Cli.Tests.Commands;

public class CodeLocationCommandsTests
{
  [Fact]
  public async Task Show_PrintsInUseMachineSharedAndPicked()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.StartWithCodeLocations("/code/shop", "../code", CodeLocationSource.Machine);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("code-location", "show");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal("/code/shop", answer.Result.GetProperty("inUse").GetString());
    Assert.Equal("/code/shop", answer.Result.GetProperty("machine").GetString());
    Assert.Equal("../code", answer.Result.GetProperty("shared").GetString());
    Assert.Equal("machine", answer.Result.GetProperty("picked").GetString());
  }

  [Fact]
  public async Task Set_Machine_WritesRightAwayWithoutSaving()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("code-location", "set", "/code/shop", "--machine");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new[] { nameof(IOpenSystem.SetMachineCodeLocation) }, openSystem.Calls);
    Assert.Equal("/code/shop", answer.Result.GetProperty("machine").GetString());
  }

  [Fact]
  public async Task Set_Shared_Saves()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("code-location", "set", "/work/code", "--shared");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new[] { nameof(IOpenSystem.SetSharedCodeLocation), nameof(IOpenSystem.Save) }, openSystem.Calls);
    Assert.Equal("../code", answer.Result.GetProperty("shared").GetString());
  }

  [Fact]
  public async Task Pick_PicksTheSource()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.StartWithCodeLocations("/code/shop", "../code", CodeLocationSource.Machine);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("code-location", "pick", "shared");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new[] { nameof(IOpenSystem.PickCodeLocationSource) }, openSystem.Calls);
    Assert.Equal("shared", answer.Result.GetProperty("picked").GetString());
  }
}
