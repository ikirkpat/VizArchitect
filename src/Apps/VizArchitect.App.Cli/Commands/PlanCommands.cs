using System.CommandLine;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// The <c>plan</c> commands: <c>list</c>, <c>show</c>, <c>start</c>, <c>edit</c>, <c>remove</c> and
/// <c>revert</c>, and <c>copy</c>. They ignore
/// <c>VIZARCHITECT_PLAN</c>: a command about one plan names it as its first argument, by ID or by
/// its <c>.vap</c> file.
/// </summary>
public sealed class PlanCommands
{
  /// <summary>What the group is typed as.</summary>
  public const string GroupName = "plan";

  private const string PlanArgumentName = "plan";
  private const string StartName = "start";
  private const string IdArgumentName = "id";
  private const string CopyName = "copy";
  private const string TargetArgumentName = "target";

  private readonly CliOptions options;
  private readonly SystemFolderRunner runner;
  private readonly ISystemSessions sessions;

  /// <summary>
  /// Creates the commands' builder.
  /// </summary>
  public PlanCommands(CliOptions options, SystemFolderRunner runner, ISystemSessions sessions)
  {
    this.options = options;
    this.runner = runner;
    this.sessions = sessions;
  }

  /// <summary>
  /// Builds the <c>plan</c> group and its commands.
  /// </summary>
  public Command Build()
  {
    Command group = new Command(GroupName, CliText.PlanGroup);
    group.Add(BuildList());
    group.Add(BuildShow());
    group.Add(BuildStart());
    group.Add(BuildEdit());
    group.Add(BuildRemove());
    group.Add(BuildRevert());
    group.Add(BuildCopy());
    return group;
  }

  private Command BuildList()
  {
    CliCommand command = new CliCommand(
      CommandNames.List,
      CliText.PlanListCommand,
      CliText.PlanListResult,
      ResultFields.PlanList,
      CommandFailures.Read);

    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult) with { Plan = null };
      return runner.Read(call, OutputMapper.PlanListOf);
    });

    return command;
  }

  private Command BuildShow()
  {
    Argument<string> planArgument = NewPlanArgument();
    CliCommand command = new CliCommand(
      CommandNames.Show,
      CliText.PlanShowCommand,
      CliText.PlanShowResult,
      ResultFields.PlanShow,
      CommandFailures.ReadRefusable);

    command.Add(planArgument);
    command.SetAction(parseResult =>
    {
      CommandCall call = CallUnder(parseResult, planArgument);
      return runner.Read(call, OutputMapper.PlanShowOf);
    });

    return command;
  }

  private Command BuildStart()
  {
    Argument<string> idArgument = new Argument<string>(IdArgumentName) { Description = CliText.NewPlanIdArgument };
    PlanOptions planOptions = PlanOptions.ForStart();
    CliCommand command = new CliCommand(
      StartName,
      CliText.PlanStartCommand,
      CliText.PlanShowResult,
      ResultFields.PlanShow,
      CommandFailures.Change);

    command.Add(idArgument);
    planOptions.AddTo(command);
    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult) with { Plan = null };
      string idText = parseResult.GetRequiredValue(idArgument);
      PlanEdit planEdit = planOptions.Read(parseResult);
      return runner.Change(
        call,
        openSystem =>
        {
          ItemId id = ItemId.Parse(idText);
          string? filePath = NewPlanFileOf(planEdit.Path, id);
          planEdit.Start(openSystem, id, filePath);
        },
        OutputMapper.PlanShowOf);
    });

    return command;
  }

  private Command BuildEdit()
  {
    Argument<string> planArgument = NewPlanArgument();
    PlanOptions planOptions = PlanOptions.ForEdit();
    CliCommand command = NewPlanChange(CommandNames.Edit, CliText.PlanEditCommand, CliText.PlanShowResult, ResultFields.PlanShow, planArgument);
    planOptions.AddTo(command);
    command.SetAction(parseResult =>
    {
      CommandCall call = CallUnder(parseResult, planArgument);
      PlanEdit planEdit = planOptions.Read(parseResult);
      return runner.Change(call, planEdit.Edit, OutputMapper.PlanShowOf);
    });

    return command;
  }

  private Command BuildRemove()
  {
    Argument<string> planArgument = NewPlanArgument();
    CliCommand command = NewPlanChange(CommandNames.Remove, CliText.PlanRemoveCommand, CliText.PlanRemoveResult, ResultFields.RemovedPlan, planArgument);
    command.SetAction(parseResult =>
    {
      CommandCall call = CallUnder(parseResult, planArgument);
      RemovedPlanOutput? removed = null;
      return runner.Change(
        call,
        openSystem =>
        {
          PlanDto plan = openSystem.Plans.First(candidate => candidate.Ref == openSystem.OpenPlanRef);
          removed = OutputMapper.RemovedPlanOf(plan);
          openSystem.DeletePlan(plan.Ref);
        },
        openSystem => removed!);
    });

    return command;
  }

  private Command BuildRevert()
  {
    Argument<string> planArgument = NewPlanArgument();
    CliCommand command = NewPlanChange(CommandNames.Revert, CliText.PlanRevertCommand, CliText.PlanShowResult, ResultFields.PlanShow, planArgument);
    command.SetAction(parseResult =>
    {
      CommandCall call = CallUnder(parseResult, planArgument);
      return runner.Change(
        call,
        openSystem => openSystem.RevertPlanItem(PlanItemRef.ForSystem(openSystem.Current.Id)),
        OutputMapper.PlanShowOf);
    });

    return command;
  }

  private Command BuildCopy()
  {
    Argument<string> planArgument = NewPlanArgument();
    Argument<string> targetArgument = new Argument<string>(TargetArgumentName) { Description = CliText.CopyTargetArgument };
    Option<bool> overwriteOption = new Option<bool>(OptionNames.Overwrite) { Description = CliText.PlanOverwriteOption };
    CliCommand command = new CliCommand(
      CopyName,
      CliText.PlanCopyCommand,
      CliText.PlanCopyResult,
      ResultFields.CopiedPlan,
      CommandFailures.ReadRefusable);

    command.Add(planArgument);
    command.Add(targetArgument);
    command.Add(overwriteOption);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult) with { Plan = null };
      PlanArgument plan = PlanArgumentOf(parseResult, planArgument);
      string target = runner.FullPathOf(parseResult.GetRequiredValue(targetArgument));
      bool overwrite = parseResult.GetValue(overwriteOption);
      return runner.Run(call, async () =>
      {
        string source = await SourceFileOf(call, plan);
        PlanFileDto planFile = await sessions.PlanFileOf(source);
        await sessions.CopyPlan(source, target, overwrite);
        string copy = PlanFileFormat.FileFor(target, planFile.PlanId);
        return OutputMapper.CopiedPlanOf(planFile, copy);
      });
    });

    return command;
  }

  // A plan file is copied from wherever it is; an ID names a plan in the system's plans folder.
  private Task<string> SourceFileOf(CommandCall call, PlanArgument plan)
  {
    if (plan.IsFile)
    {
      return Task.FromResult(runner.FullPathOf(plan.Text));
    }

    return runner.PlansFolderFileOf(call, plan.Id);
  }

  // A new plan's file: <id>.vap in a folder given, or the .vap file given. One that's already
  // there is refused, since the command line can't ask before writing over it.
  private string? NewPlanFileOf(string? pathText, ItemId id)
  {
    if (pathText is null)
    {
      return null;
    }

    string fullPath = runner.FullPathOf(pathText);
    string filePath = PlanFileFormat.FileFor(fullPath, id);
    if (File.Exists(filePath))
    {
      throw new DomainRuleException(string.Format(CliText.PlanFileAlreadyThereFormat, filePath));
    }

    return filePath;
  }

  // A command that changes the plan its first argument names, and saves, under the edit lock.
  private CliCommand NewPlanChange(string name, string description, string result, IReadOnlyList<ResultField> resultFields, Argument<string> planArgument)
  {
    CliCommand command = new CliCommand(name, description, result, resultFields, CommandFailures.Change);
    command.Add(planArgument);
    command.Add(options.Session);
    return command;
  }

  private static Argument<string> NewPlanArgument() => new Argument<string>(PlanArgumentName) { Description = CliText.PlanArgument };

  // The command runs under the plan its argument names, whatever VIZARCHITECT_PLAN says.
  private CommandCall CallUnder(ParseResult parseResult, Argument<string> planArgument)
  {
    return options.CallFrom(parseResult) with { Plan = PlanArgumentOf(parseResult, planArgument) };
  }

  private static PlanArgument PlanArgumentOf(ParseResult parseResult, Argument<string> planArgument)
  {
    return new PlanArgument(parseResult.GetRequiredValue(planArgument).Trim());
  }
}
