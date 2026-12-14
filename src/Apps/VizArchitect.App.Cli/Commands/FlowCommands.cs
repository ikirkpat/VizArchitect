using System.CommandLine;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// The <c>flow</c> commands: a member's method flow, and the steps a plan adds to it, changes,
/// moves or removes.
/// </summary>
public sealed class FlowCommands
{
  private const string GroupName = "flow";
  private const string MemberArgumentName = "member";
  private const string StepArgumentName = "step";

  private readonly CliOptions options;
  private readonly SystemFolderRunner runner;
  private readonly Option<bool> platformLibrariesOption = new Option<bool>("--platform-libraries") { Description = CliText.PlatformLibrariesOption };
  private readonly Option<bool> diffsOnlyOption = new Option<bool>(OptionNames.DiffsOnly) { Description = CliText.DiffsOnlyOption };

  /// <summary>
  /// Creates the commands' builder.
  /// </summary>
  public FlowCommands(CliOptions options, SystemFolderRunner runner)
  {
    this.options = options;
    this.runner = runner;
  }

  /// <summary>
  /// Builds the <c>flow</c> group and its commands.
  /// </summary>
  public Command Build()
  {
    Command group = new Command(GroupName, CliText.FlowGroup);
    group.Add(BuildShow());
    group.Add(BuildAdd());
    group.Add(BuildEdit());
    group.Add(BuildMove());
    group.Add(BuildRemove());
    group.Add(BuildRevert());
    return group;
  }

  private Command BuildShow()
  {
    Argument<string> memberArgument = MemberArgument();
    CliCommand command = new CliCommand(
      CommandNames.Show,
      CliText.FlowShowCommand,
      CliText.FlowShowResult,
      ResultFields.Flow,
      CommandFailures.ReadRefusable);

    command.Add(memberArgument);
    command.Add(platformLibrariesOption);
    command.Add(diffsOnlyOption);
    command.Add(options.Grouping);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string memberText = parseResult.GetRequiredValue(memberArgument);
      bool showsPlatformLibraries = parseResult.GetValue(platformLibrariesOption);
      bool isDiffsOnly = parseResult.GetValue(diffsOnlyOption);

      return runner.Read(call, openSystem =>
      {
        CodeBoxRef member = ScopeText.ParseBox(memberText);
        CodeGrouping grouping = options.GroupingOf(parseResult, openSystem);

        MethodFlowRequest request = new MethodFlowRequest(
          member,
          Array.Empty<string>(),
          Array.Empty<string>(),
          false,
          showsPlatformLibraries,
          isDiffsOnly,
          grouping);

        MethodFlowDto flow = openSystem.MethodFlowFor(request);
        return OutputMapper.FlowOf(member, flow, isDiffsOnly);
      });
    });

    return command;
  }

  private Command BuildAdd()
  {
    Argument<string> memberArgument = MemberArgument();
    Option<string> kindOption = new Option<string>(OptionNames.Kind) { Description = CliText.FlowKindOption, Required = true };
    StepContentOptions content = new StepContentOptions();
    StepPlaceOptions place = new StepPlaceOptions();
    CliCommand command = WriteCommand(CommandNames.Add, CliText.FlowAddCommand, memberArgument);
    command.Add(kindOption);
    content.AddTo(command);
    place.AddTo(command);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      return runner.Change(
        call,
        openSystem =>
        {
          CodeBoxRef member = ScopeText.ParseBox(parseResult.GetRequiredValue(memberArgument));
          FlowNodeKind kind = FlowKindText.ParseStepKind(parseResult.GetRequiredValue(kindOption));
          string? text = OptionalText.Of(parseResult.GetValue(content.Text));
          FlowStepDraft draft = new FlowStepDraft(member, kind, content.UsesIn(parseResult), text, parseResult.GetValue(content.Name), place.In(parseResult));
          openSystem.AddFlowStep(draft);
        },
        openSystem => new EmptyOutput());
    });

    return command;
  }

  // Options left out keep what the step has. A step is edited as the kind it has in the code,
  // which a member use drawn as a decision over implementations or an arrow back doesn't show.
  private Command BuildEdit()
  {
    Argument<string> memberArgument = MemberArgument();
    Argument<string> stepArgument = StepArgument();
    StepContentOptions content = new StepContentOptions();
    CliCommand command = WriteCommand(CommandNames.Edit, CliText.FlowEditCommand, memberArgument, stepArgument);
    content.AddTo(command);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      return runner.Change(
        call,
        openSystem =>
        {
          FlowStepRef step = StepOf(parseResult, memberArgument, stepArgument);
          FlowNodeDto current = CurrentStep(openSystem, step);
          FlowNodeKind kind = current.StepKind ?? current.Kind;
          CodeBoxRef? uses = kind == FlowNodeKind.MemberUse ? content.UsesIn(parseResult) ?? current.Box : null;
          string? text = OptionalText.Edited(parseResult.GetValue(content.Text), current.Text);
          string? name = kind == FlowNodeKind.InnerFunction ? parseResult.GetValue(content.Name) ?? current.Name : null;
          FlowStepDraft draft = new FlowStepDraft(step.Member, kind, uses, text, name, new FlowPlace(null, 0, null));
          openSystem.EditFlowStep(step, draft);
        },
        openSystem => new EmptyOutput());
    });

    return command;
  }

  private Command BuildMove()
  {
    Argument<string> memberArgument = MemberArgument();
    Argument<string> stepArgument = StepArgument();
    StepPlaceOptions place = new StepPlaceOptions();
    CliCommand command = WriteCommand(CommandNames.Move, CliText.FlowMoveCommand, memberArgument, stepArgument);
    place.AddTo(command);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      return runner.Change(
        call,
        openSystem => openSystem.MoveFlowStep(StepOf(parseResult, memberArgument, stepArgument), place.In(parseResult)),
        openSystem => new EmptyOutput());
    });

    return command;
  }

  private Command BuildRemove()
  {
    Argument<string> memberArgument = MemberArgument();
    Argument<string> stepArgument = StepArgument();
    CliCommand command = WriteCommand(CommandNames.Remove, CliText.FlowRemoveCommand, memberArgument, stepArgument);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      return runner.Change(
        call,
        openSystem => openSystem.RemoveFlowStep(StepOf(parseResult, memberArgument, stepArgument)),
        openSystem => new EmptyOutput());
    });

    return command;
  }

  private Command BuildRevert()
  {
    Argument<string> memberArgument = MemberArgument();
    Argument<string> stepArgument = StepArgument();
    return new RevertVerb(options, runner).Build(
      CliText.FlowRevertCommand,
      (parseResult, openSystem) =>
      {
        FlowStepRef step = StepOf(parseResult, memberArgument, stepArgument);
        return PlanItemRef.ForFlowStep(step.Member, step.Key);
      },
      memberArgument,
      stepArgument);
  }

  // A write answers with nothing, saves, and fails as any change does.
  private CliCommand WriteCommand(string name, string description, params Argument<string>[] arguments)
  {
    CliCommand command = new CliCommand(name, description, CliText.EmptyResult, ResultFields.Empty, CommandFailures.Change);
    foreach (Argument<string> argument in arguments)
    {
      command.Add(argument);
    }

    command.Add(options.Session);
    return command;
  }

  private static Argument<string> MemberArgument()
  {
    return new Argument<string>(MemberArgumentName) { Description = CliText.FlowMemberArgument };
  }

  private static Argument<string> StepArgument()
  {
    return new Argument<string>(StepArgumentName) { Description = CliText.FlowStepArgument };
  }

  private static FlowStepRef StepOf(ParseResult parseResult, Argument<string> memberArgument, Argument<string> stepArgument)
  {
    CodeBoxRef member = ScopeText.ParseBox(parseResult.GetRequiredValue(memberArgument));
    return new FlowStepRef(member, parseResult.GetRequiredValue(stepArgument).Trim());
  }

  // The step as the member's flow shows it now.
  private static FlowNodeDto CurrentStep(IOpenSystem openSystem, FlowStepRef step)
  {
    MethodFlowDto flow = openSystem.MethodFlowFor(new MethodFlowRequest(step.Member, Array.Empty<string>(), Array.Empty<string>(), false, false));
    return WithChildren(flow.Root).FirstOrDefault(node => node.Step == step)
      ?? throw new DomainRuleException(string.Format(CliText.NoFlowStepFormat, step.Key));
  }

  private static IEnumerable<FlowNodeDto> WithChildren(FlowNodeDto node)
  {
    return node.Branches.SelectMany(branch => branch.Nodes).SelectMany(WithChildren).Prepend(node);
  }

  // What a step holds: the member it uses, its text and its name.
  private sealed class StepContentOptions
  {
    public Option<string?> Uses { get; } = new Option<string?>(OptionNames.Uses) { Description = CliText.FlowUsesOption };

    public Option<string?> Text { get; } = new Option<string?>(OptionNames.StepText) { Description = CliText.FlowStepTextOption };

    public Option<string?> Name { get; } = new Option<string?>(OptionNames.Name) { Description = CliText.FlowStepNameOption };

    public void AddTo(Command command)
    {
      command.Add(Uses);
      command.Add(Text);
      command.Add(Name);
    }

    public CodeBoxRef? UsesIn(ParseResult parseResult)
    {
      string? usesText = parseResult.GetValue(Uses);
      return usesText is null ? null : ScopeText.ParseBox(usesText);
    }
  }

  // Where a step goes: in which branch of which step, and after which step.
  private sealed class StepPlaceOptions
  {
    public Option<string?> Parent { get; } = new Option<string?>(OptionNames.Parent) { Description = CliText.FlowParentOption };

    public Option<int> Branch { get; } = new Option<int>(OptionNames.Branch) { Description = CliText.FlowBranchOption };

    public Option<string?> After { get; } = new Option<string?>(OptionNames.After) { Description = CliText.FlowAfterOption };

    public void AddTo(Command command)
    {
      command.Add(Parent);
      command.Add(Branch);
      command.Add(After);
    }

    public FlowPlace In(ParseResult parseResult)
    {
      return new FlowPlace(parseResult.GetValue(Parent), parseResult.GetValue(Branch), parseResult.GetValue(After));
    }
  }
}
