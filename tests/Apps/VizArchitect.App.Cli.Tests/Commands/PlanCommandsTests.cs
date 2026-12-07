using System.Text.Json;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Tests.Commands;

public class PlanCommandsTests
{
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");
  private static readonly DateTimeOffset StartedAt = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

  [Fact]
  public async Task List_GivesFolderPlansThenRecentWithFileAndRecent()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    ItemId refundsId = ItemId.Parse("refunds");
    openSystem.StartWithPlans(
      new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, StartedAt, FakePlans.InPlansFolder(PlanId), "/work/shop/plans/add-payments.vap"),
      new PlanDto(refundsId, "Refunds", null, Array.Empty<string>(), StartedAt, StartedAt, PlanRef.ForFile("/archive/refunds.vap"), "/archive/refunds.vap", true));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("plan", "list");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    JsonElement[] plans = answer.Result.EnumerateArray().ToArray();
    Assert.Equal(
      new (string?, string?, string?, bool)[] { ("add-payments", "Add payments", "/work/shop/plans/add-payments.vap", false), ("refunds", "Refunds", "/archive/refunds.vap", true) },
      plans.Select(plan => (plan.GetProperty("id").GetString(), plan.GetProperty("title").GetString(), plan.GetProperty("file").GetString(), plan.GetProperty("recent").GetBoolean())));
  }

  [Theory]
  [InlineData("add-payments", "/work/shop/plans/add-payments.vap", false)]
  [InlineData("/archive/add-payments.vap", "/archive/add-payments.vap", true)]
  public async Task Show_APlanByIdOrFile_GivesItsDetailsAndChangeTree(string plan, string file, bool isRecent)
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    string[] links = new[] { "https://tickets.example/PAY-1" };
    PlanDto inPlansFolder = new PlanDto(PlanId, "Add payments", "Cards", links, StartedAt, StartedAt, FakePlans.InPlansFolder(PlanId), "/work/shop/plans/add-payments.vap");
    PlanDto atFile = new PlanDto(PlanId, "Add payments", "Cards", links, StartedAt, StartedAt, PlanRef.ForFile("/archive/add-payments.vap"), "/archive/add-payments.vap", true);
    openSystem.StartWithPlans(inPlansFolder);
    openSystem.PutPlanFile("/archive/add-payments.vap", atFile);
    sessions.PutPlanFile("/archive/add-payments.vap", new PlanFileDto(CliRun.DefaultSystemFile, PlanId, "Add payments", true));
    PlanStatusDto isNew = new PlanStatusDto(new[] { PlanStatus.New }, null);
    openSystem.PlanChanges = new[] { new PlanChangeDto(PlanItemRef.ForComponent(ItemId.Parse("billing")), "Billing", "«component»", isNew, null, null, null, Array.Empty<PlanChangeDto>()) };
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("plan", "show", plan);

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(
      ("add-payments", "Cards", file, isRecent),
      (answer.Result.GetProperty("id").GetString(), answer.Result.GetProperty("description").GetString(), answer.Result.GetProperty("file").GetString(), answer.Result.GetProperty("recent").GetBoolean()));
    JsonElement change = Assert.Single(answer.Result.GetProperty("changes").EnumerateArray());
    Assert.Equal("component:billing", change.GetProperty("item").GetString());
  }

  [Fact]
  public async Task Show_WithPlanOptionToo_IsAUsageError()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    SampleSystem.PutInWithAPlan(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("plan", "show", "add-payments", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.UsageExitCode, answer.ExitCode);
    Assert.Equal(CliText.PlanOptionWithPlanCommandReason, answer.Error.GetProperty("message").GetString());
  }

  [Fact]
  public async Task Start_WithAPathFolder_WritesIdVapThere()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("plan", "start", "add-payments", "--title", "Add payments", "--path", "../archive");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal("/work/archive/add-payments.vap", Assert.Single(openSystem.Plans).FilePath);
    Assert.Equal("/work/archive/add-payments.vap", answer.Json.GetProperty("planFile").GetString());
  }

  [Fact]
  public async Task Start_WithAPathVap_WritesThatFile()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("plan", "start", "add-payments", "--title", "Add payments", "--path", "/archive/payments.vap");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal("/archive/payments.vap", Assert.Single(openSystem.Plans).FilePath);
  }

  [Fact]
  public async Task Start_WithoutPath_UsesThePlansFolder()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("plan", "start", "add-payments", "--title", "Add payments", "--description", "Cards", "--link", "https://tickets.example/PAY-1");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    PlanDto plan = Assert.Single(openSystem.Plans);
    Assert.Equal((FakePlans.InPlansFolder(PlanId), "Cards"), (plan.Ref, plan.Description));
    Assert.Equal(new[] { "https://tickets.example/PAY-1" }, plan.Links);
    Assert.Equal("add-payments", answer.Result.GetProperty("id").GetString());
  }

  [Fact]
  public async Task Start_IgnoresVizarchitectPlan()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);
    run.SetEnvironment(PlanChoice.EnvironmentVariable, "other");

    // When
    CliAnswer answer = await run.Run("plan", "start", "add-payments", "--title", "Add payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(PlanId, Assert.Single(openSystem.Plans).Id);
  }

  [Fact]
  public async Task Start_AtAFileThatIsThere_FailsAsRule()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);
    string existing = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + ".vap");
    File.WriteAllText(existing, "{}");

    try
    {
      // When
      CliAnswer answer = await run.Run("plan", "start", "add-payments", "--title", "Add payments", "--path", existing);

      // Then
      Assert.Equal(ErrorKinds.Rule, answer.ErrorKind);
      Assert.Equal(string.Format(CliText.PlanFileAlreadyThereFormat, existing), answer.Error.GetProperty("message").GetString());
    }
    finally
    {
      File.Delete(existing);
    }
  }

  [Fact]
  public async Task Edit_NewIdAndTitle_EditsThePlan()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", "Cards", new[] { "old" }, StartedAt, StartedAt, FakePlans.InPlansFolder(PlanId), null));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("plan", "edit", "add-payments", "--new-id", "card-payments", "--title", "Card payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    PlanDto plan = Assert.Single(openSystem.Plans);
    Assert.Equal((ItemId.Parse("card-payments"), "Card payments", "Cards"), (plan.Id, plan.Title, plan.Description));
    Assert.Equal(new[] { "old" }, plan.Links);
    Assert.Equal("card-payments", answer.Result.GetProperty("id").GetString());
  }

  [Fact]
  public async Task Edit_WithNoOption_IsAUsageError()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    SampleSystem.PutInWithAPlan(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("plan", "edit", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.UsageExitCode, answer.ExitCode);
    Assert.Equal(CliText.PlanEditNeedsAnOptionReason, answer.Error.GetProperty("message").GetString());
  }

  [Fact]
  public async Task Remove_DeletesThePlan()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, StartedAt, FakePlans.InPlansFolder(PlanId), "/work/shop/plans/add-payments.vap"));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("plan", "remove", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Empty(openSystem.Plans);
    Assert.Equal(
      ("add-payments", "/work/shop/plans/add-payments.vap"),
      (answer.Result.GetProperty("id").GetString(), answer.Result.GetProperty("file").GetString()));
  }

  [Fact]
  public async Task Revert_DropsEveryChange()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutInWithAPlan(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("plan", "revert", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(
      (nameof(IOpenSystem.RevertPlanItem), (object?)PlanItemRef.ForSystem(openSystem.Current.Id)),
      (write.Method, Assert.Single(write.Arguments)));
  }

  [Fact]
  public async Task Copy_ByIdToAFolder_CopiesAndAnswersWithTheCopy()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, StartedAt, FakePlans.InPlansFolder(PlanId), "/work/shop/plans/add-payments.vap"));
    sessions.PutPlanFile("/work/shop/plans/add-payments.vap", new PlanFileDto(CliRun.DefaultSystemFile, PlanId, "Add payments", true));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("plan", "copy", "add-payments", "/archive");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new FakeSystemSessions.PlanCopy("/work/shop/plans/add-payments.vap", "/archive", false), Assert.Single(sessions.Copies));
    Assert.Equal(
      ("add-payments", "Add payments", "/archive/add-payments.vap", CliRun.DefaultSystemFile),
      (answer.Result.GetProperty("id").GetString(), answer.Result.GetProperty("title").GetString(), answer.Result.GetProperty("file").GetString(), answer.Result.GetProperty("systemFile").GetString()));
  }

  [Fact]
  public async Task Copy_ByFile_NeedsNoSystem()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutPlanFile("/archive/add-payments.vap", new PlanFileDto("/elsewhere/shop/shop.vas", PlanId, "Add payments", false));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("plan", "copy", "/archive/add-payments.vap", "/backup/old-payments.vap");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new FakeSystemSessions.PlanCopy("/archive/add-payments.vap", "/backup/old-payments.vap", false), Assert.Single(sessions.Copies));
    Assert.Equal("/backup/old-payments.vap", answer.Result.GetProperty("file").GetString());
  }

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public async Task Copy_FileExists_FailsAsRuleUnlessOverwrite(bool overwrite)
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutPlanFile("/archive/add-payments.vap", new PlanFileDto(CliRun.DefaultSystemFile, PlanId, "Add payments", true));
    if (!overwrite)
    {
      sessions.FailCopyWith(new DomainRuleException("There's already a plan file at /backup/add-payments.vap."));
    }

    CliRun run = new CliRun(sessions);
    string[] args = overwrite
      ? new[] { "plan", "copy", "/archive/add-payments.vap", "/backup", "--overwrite" }
      : new[] { "plan", "copy", "/archive/add-payments.vap", "/backup" };

    // When
    CliAnswer answer = await run.Run(args);

    // Then
    if (overwrite)
    {
      Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
      Assert.True(Assert.Single(sessions.Copies).Overwrite);
    }
    else
    {
      Assert.Equal(AnswerWriter.ErrorExitCode, answer.ExitCode);
      Assert.Equal(ErrorKinds.Rule, answer.ErrorKind);
    }
  }

  [Fact]
  public async Task Copy_TakesNoEditLock()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, StartedAt, FakePlans.InPlansFolder(PlanId), "/work/shop/plans/add-payments.vap"));
    sessions.PutPlanFile("/work/shop/plans/add-payments.vap", new PlanFileDto(CliRun.DefaultSystemFile, PlanId, "Add payments", true));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("plan", "copy", "add-payments", "/archive");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.All(sessions.OpenedEditorIds, Assert.Null);
  }
}
