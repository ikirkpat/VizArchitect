using System.CommandLine;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// The <c>code</c> commands: reading build units' code and planning new code in a plan.
/// </summary>
public sealed class CodeCommands
{
  private const string GroupName = "code";
  private const string GenerateName = "generate";
  private const string RefreshAllName = "refresh-all";
  private const string BuildUnitsArgumentName = "build-units";
  private const string KindsName = "kinds";
  private const string OwnerArgumentName = "owner";
  private const string NodeArgumentName = "node";
  private const string NameArgumentName = "name";
  private const string DetailOptionName = "--detail";

  private readonly CliOptions options;
  private readonly SystemFolderRunner runner;

  /// <summary>
  /// Creates the commands' builder.
  /// </summary>
  public CodeCommands(CliOptions options, SystemFolderRunner runner)
  {
    this.options = options;
    this.runner = runner;
  }

  /// <summary>
  /// Builds the <c>code</c> group and its commands.
  /// </summary>
  public Command Build()
  {
    Command group = new Command(GroupName, CliText.CodeGroup);
    group.Add(BuildGenerate());
    group.Add(BuildRefreshAll());
    group.Add(BuildKinds());
    group.Add(BuildAdd());
    group.Add(BuildEdit());
    group.Add(BuildMove());
    group.Add(BuildRemove());
    group.Add(BuildRevert());
    return group;
  }

  private Command BuildGenerate()
  {
    Argument<string[]> buildUnitsArgument = new Argument<string[]>(BuildUnitsArgumentName)
    {
      Description = CliText.BuildUnitsArgument,
      Arity = ArgumentArity.OneOrMore,
    };

    CliCommand command = new CliCommand(

      GenerateName,

      CliText.CodeGenerateCommand,

      CliText.BuildUnitListResult,

      ResultFields.BuildUnits,

      CommandFailures.Change);

    Option<int?> parallelOption = ParallelOption();
    command.Add(buildUnitsArgument);
    command.Add(parallelOption);
    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string[] buildUnitTexts = parseResult.GetRequiredValue(buildUnitsArgument);
      int? buildUnitsAtOnce = parseResult.GetValue(parallelOption);
      ProgressLog progress = new ProgressLog(call.Log);

      return runner.Change(
        call,
        openSystem => openSystem.GenerateCode(BuildUnitsOf(buildUnitTexts), progress, buildUnitsAtOnce),
        openSystem => Generated(openSystem, BuildUnitsOf(buildUnitTexts)));
    });

    return command;
  }

  private Command BuildRefreshAll()
  {
    CliCommand command = new CliCommand(
      RefreshAllName,
      CliText.CodeRefreshAllCommand,
      CliText.BuildUnitListResult,
      ResultFields.BuildUnits,
      CommandFailures.Change);

    Option<int?> parallelOption = ParallelOption();
    command.Add(parallelOption);
    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      int? buildUnitsAtOnce = parseResult.GetValue(parallelOption);
      ProgressLog progress = new ProgressLog(call.Log);

      return runner.Change(
        call,
        openSystem => openSystem.RefreshAllCode(progress, buildUnitsAtOnce),
        openSystem => Generated(openSystem, null));
    });

    return command;
  }

  // How many build units to read at once for this run; refused below 1, before anything is read.
  // A value that isn't a whole number at all is refused by the parser itself.
  private static Option<int?> ParallelOption()
  {
    Option<int?> option = new Option<int?>(OptionNames.Parallel) { Description = CliText.ParallelOption };
    option.Validators.Add(result =>
    {
      string? text = result.Tokens.SingleOrDefault()?.Value;
      if (!int.TryParse(text, out int value))
      {
        return;
      }

      if (value < GenerationLimit.Minimum)
      {
        result.AddError(CliText.ParallelBelowOneReason);
      }
    });

    return option;
  }

  private Command BuildKinds()
  {
    Argument<string> ownerArgument = OwnerArgument();

    CliCommand command = new CliCommand(
      KindsName,
      CliText.CodeKindsCommand,
      CliText.PlanningKindsResult,
      ResultFields.PlanningKinds,
      CommandFailures.Read);

    command.Add(ownerArgument);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string ownerText = parseResult.GetRequiredValue(ownerArgument);
      return runner.Read(call, openSystem =>
      {
        CodeOwnerRef owner = ScopeText.ParseOwner(ownerText);
        PlanningHelpDto help = openSystem.PlanningHelpFor(owner);
        List<PlanningKindOutput> kinds = help.Kinds.Select(OutputMapper.PlanningKindOf).ToList();
        return new PlanningKindsOutput(kinds);
      });
    });

    return command;
  }

  private Command BuildAdd()
  {
    Argument<string> ownerArgument = OwnerArgument();
    Argument<string> nameArgument = new Argument<string>(NameArgumentName) { Description = CliText.CodeNameArgument };
    Option<string?> kindOption = KindOption(true);
    Option<string?> parentOption = new Option<string?>(OptionNames.Parent) { Description = CliText.ParentOption };
    Option<string?> descriptionOption = ItemOptions.Description();
    Option<string[]> detailOption = DetailOption();

    CliCommand command = new CliCommand(
      CommandNames.Add,
      CliText.CodeAddCommand,
      CliText.BoxResult,
      ResultFields.Box,
      CommandFailures.Change);

    command.Add(ownerArgument);
    command.Add(nameArgument);
    command.Add(kindOption);
    command.Add(parentOption);
    command.Add(descriptionOption);
    command.Add(detailOption);
    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string ownerText = parseResult.GetRequiredValue(ownerArgument);
      string name = parseResult.GetRequiredValue(nameArgument);
      string kindText = parseResult.GetRequiredValue(kindOption)!;
      string? parentText = parseResult.GetValue(parentOption);
      string? description = OptionalText.Of(parseResult.GetValue(descriptionOption));
      string[] detailTexts = parseResult.GetValue(detailOption) ?? Array.Empty<string>();
      PlanningKindChoice? kind = null;

      return runner.Change(
        call,
        openSystem =>
        {
          CodeOwnerRef owner = ScopeText.ParseOwner(ownerText);
          CodeKey? parent = ParentOf(parentText);
          Dictionary<string, string> details = DetailOptions.Parse(detailTexts);
          kind = PlanningKinds.Pick(openSystem.PlanningHelpFor(owner), kindText);
          openSystem.AddCodeNode(owner, parent, kind.Kind, kind.Label, name, description, details);
        },
        openSystem =>
        {
          CodeOwnerRef owner = ScopeText.ParseOwner(ownerText);
          CodeScopeRef level = CodeBoxes.LevelUnder(owner, ParentOf(parentText));
          return BoxAnswer(CodeBoxes.Named(openSystem, level, owner, name, kind!.Label));
        });
    });

    return command;
  }

  private Command BuildEdit()
  {
    Argument<string> nodeArgument = NodeArgument();
    Option<string?> nameOption = ItemOptions.Name(false);
    Option<string?> kindOption = KindOption(false);
    Option<string?> descriptionOption = ItemOptions.Description();
    Option<string[]> detailOption = DetailOption();

    CliCommand command = new CliCommand(
      CommandNames.Edit,
      CliText.CodeEditCommand,
      CliText.BoxResult,
      ResultFields.Box,
      CommandFailures.Change);

    command.Add(nodeArgument);
    command.Add(nameOption);
    command.Add(kindOption);
    command.Add(descriptionOption);
    command.Add(detailOption);
    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string nodeText = parseResult.GetRequiredValue(nodeArgument);
      string? nameText = parseResult.GetValue(nameOption);
      string? kindText = parseResult.GetValue(kindOption);
      string? descriptionText = parseResult.GetValue(descriptionOption);
      string[] detailTexts = parseResult.GetValue(detailOption) ?? Array.Empty<string>();
      CodeScopeRef level = default;
      CodeBoxDto? edited = null;

      return runner.Change(
        call,
        openSystem =>
        {
          CodeBoxRef node = NodeOf(nodeText);
          Dictionary<string, string> givenDetails = DetailOptions.Parse(detailTexts);
          level = CodeBoxes.LevelOf(openSystem, node);
          CodeBoxDto current = CodeBoxes.WithRef(openSystem, level, node)
            ?? throw new DomainRuleException(string.Format(CliText.NoBoxFormat, nodeText));

          string kindLabel = current.KindLabel;
          if (kindText is not null && current.Kind is CodeNodeKind kind)
          {
            kindLabel = PlanningKinds.Pick(openSystem.PlanningHelpFor(node.Owner), kind, kindText).Label;
          }

          string? description = OptionalText.Edited(descriptionText, current.Description);
          Dictionary<string, string> details = EditedDetails(current.Details, givenDetails);
          edited = current with { Name = nameText ?? current.Name, KindLabel = kindLabel };
          openSystem.EditCodeNode(node, kindLabel, edited.Name, description, details);
        },
        openSystem => BoxAnswer(CodeBoxes.Named(openSystem, level, edited!.Ref.Owner, edited.Name, edited.KindLabel)));
    });

    return command;
  }

  private Command BuildMove()
  {
    Argument<string> nodeArgument = NodeArgument();
    Option<string?> parentOption = new Option<string?>(OptionNames.Parent) { Description = CliText.MoveParentOption };
    Option<bool> removeUnusedLinksOption = new Option<bool>(OptionNames.RemoveUnusedLinks) { Description = CliText.RemoveUnusedLinksOption };

    CliCommand command = new CliCommand(
      CommandNames.Move,
      CliText.CodeMoveCommand,
      CliText.MovedResult,
      ResultFields.Moved,
      CommandFailures.Change);

    command.Add(nodeArgument);
    command.Add(parentOption);
    command.Add(removeUnusedLinksOption);
    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string nodeText = parseResult.GetRequiredValue(nodeArgument);
      string? parentText = parseResult.GetValue(parentOption);
      bool removesUnusedLinks = parseResult.GetValue(removeUnusedLinksOption);
      CodeMoveCheckDto? check = null;
      IReadOnlyList<DroppedPlacementOutput> dropped = Array.Empty<DroppedPlacementOutput>();

      // The checks come first, for what the move changes; a refusal still comes from the move.
      return runner.Change(
        call,
        openSystem =>
        {
          CodeBoxRef node = NodeOf(nodeText);
          CodeBoxRef parent = MoveParentOf(node, parentText);
          check = openSystem.CodeMoveCheckFor(node, parent);
          dropped = MoveReports.DroppedByMove(openSystem, new[] { node }, parent);
          openSystem.MoveCodeNode(node, parent, removesUnusedLinks);
        },
        openSystem =>
        {
          CodeBoxRef node = NodeOf(nodeText);
          CodeBoxRef parent = MoveParentOf(node, parentText);
          CodeBoxRef moved = CodeBoxRef.ForNode(parent.Owner, node.Key!);
          CodeScopeRef level = CodeBoxes.LevelUnder(parent.Owner, parent.Key);
          return OutputMapper.Moved(CodeBoxes.WithRef(openSystem, level, moved), check!, removesUnusedLinks, dropped);
        });
    });

    return command;
  }

  private Command BuildRevert()
  {
    Argument<string> nodeArgument = NodeArgument();
    return new RevertVerb(options, runner).Build(
      CliText.CodeRevertCommand,
      (parseResult, openSystem) =>
      {
        CodeBoxRef node = NodeOf(parseResult.GetRequiredValue(nodeArgument));
        return PlanItemRef.ForBox(CodeBoxes.ItemKindOf(openSystem, node), node);
      },
      nodeArgument);
  }

  private Command BuildRemove()
  {
    Argument<string> nodeArgument = NodeArgument();

    CliCommand command = new CliCommand(
      CommandNames.Remove,
      CliText.CodeRemoveCommand,
      CliText.EmptyResult,
      ResultFields.Empty,
      CommandFailures.Change);

    command.Add(nodeArgument);
    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string nodeText = parseResult.GetRequiredValue(nodeArgument);
      return runner.Change(
        call,
        openSystem => openSystem.RemoveCodeNode(NodeOf(nodeText)),
        openSystem => new EmptyOutput());
    });

    return command;
  }

  private static Argument<string> OwnerArgument()
  {
    return new Argument<string>(OwnerArgumentName) { Description = CliText.CodeOwnerArgument };
  }

  private static Argument<string> NodeArgument()
  {
    return new Argument<string>(NodeArgumentName) { Description = CliText.CodeNodeArgument };
  }

  private static Option<string?> KindOption(bool isRequired)
  {
    return new Option<string?>(OptionNames.Kind)
    {
      Description = CliText.KindOption,
      Required = isRequired,
    };
  }

  private static Option<string[]> DetailOption()
  {
    return new Option<string[]>(DetailOptionName) { Description = CliText.DetailOption };
  }

  // A node argument or option: a node: form, not a build unit or package.
  private static CodeBoxRef NodeOf(string text)
  {
    CodeBoxRef box = ScopeText.ParseBox(text);
    if (box.Key is null)
    {
      throw new FormatException(string.Format(CliText.NotANodeFormat, text));
    }

    return box;
  }

  // Where code move puts the node: a code item in any build unit or package, or the top of a build
  // unit or package; with none given, the top of its own.
  private static CodeBoxRef MoveParentOf(CodeBoxRef node, string? text)
  {
    if (text is null)
    {
      return CodeBoxRef.ForOwner(node.Owner);
    }

    CodeBoxRef parent = ScopeText.ParseBox(text);
    if (parent.Owner.ComponentId is not null)
    {
      throw new FormatException(string.Format(CliText.NotAMoveParentFormat, text));
    }

    return parent;
  }

  private static CodeKey? ParentOf(string? text)
  {
    if (text is null)
    {
      return null;
    }

    return NodeOf(text).Key;
  }

  // What the item has, with each detail given replacing the one of that name.
  private static Dictionary<string, string> EditedDetails(IReadOnlyDictionary<string, string>? current, Dictionary<string, string> given)
  {
    Dictionary<string, string> details = current?.ToDictionary(detail => detail.Key, detail => detail.Value)
      ?? new Dictionary<string, string>();

    foreach (KeyValuePair<string, string> detail in given)
    {
      details[detail.Key] = detail.Value;
    }

    return details;
  }

  private static SingleBoxOutput BoxAnswer(CodeBoxDto? box)
  {
    if (box is null)
    {
      return new SingleBoxOutput(null);
    }

    return new SingleBoxOutput(OutputMapper.BoxOf(box));
  }

  private static List<BuildUnitRef> BuildUnitsOf(string[] texts) => texts.Select(ScopeText.ParseBuildUnit).ToList();

  // The build units asked for, or every build unit when none were.
  private static BuildUnitsOutput Generated(IOpenSystem openSystem, IReadOnlyList<BuildUnitRef>? asked)
  {
    List<BuildUnitOutput> buildUnits = openSystem.Current.Components
      .SelectMany(component => component.BuildUnits)
      .Where(buildUnit => asked is null || asked.Contains(new BuildUnitRef(buildUnit.ComponentId, buildUnit.Id)))
      .Select(OutputMapper.BuildUnitOf)
      .ToList();

    return new BuildUnitsOutput(buildUnits);
  }
}
