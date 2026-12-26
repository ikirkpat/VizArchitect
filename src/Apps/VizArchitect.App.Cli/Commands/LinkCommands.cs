using System.CommandLine;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// The <c>link</c> commands.
/// </summary>
public sealed class LinkCommands
{
  private const string GroupName = "link";
  private const string TargetsName = "targets";
  private const string SourceArgumentName = "source";
  private const string TargetArgumentName = "target";

  private readonly CliOptions options;
  private readonly SystemFolderRunner runner;
  private readonly Option<string?> scopeOption = new Option<string?>(OptionNames.Scope) { Description = CliText.LinkScopeOption };
  private readonly Option<string> pointOption = RequiredOption("--point", CliText.SourcePointOption);
  private readonly Argument<string> sourceArgument = new Argument<string>(SourceArgumentName) { Description = CliText.LinkSourceArgument };

  /// <summary>
  /// Creates the commands' builder.
  /// </summary>
  public LinkCommands(CliOptions options, SystemFolderRunner runner)
  {
    this.options = options;
    this.runner = runner;
  }

  /// <summary>
  /// Builds the <c>link</c> group and its commands.
  /// </summary>
  public Command Build()
  {
    Command group = new Command(GroupName, CliText.LinkGroup);
    group.Add(BuildList());
    group.Add(BuildTargets());
    group.Add(BuildAddOrRemove(CommandNames.Add, CliText.LinkAddCommand, CliText.LinkResult, ResultFields.Link));
    group.Add(BuildAddOrRemove(CommandNames.Remove, CliText.LinkRemoveCommand, CliText.EmptyResult, ResultFields.Empty));
    group.Add(BuildRevert());
    return group;
  }

  private Command BuildList()
  {
    CliCommand command = new CliCommand(
      CommandNames.List,
      CliText.LinkListCommand,
      CliText.LinkListResult,
      ResultFields.Links,
      CommandFailures.Read);

    command.Add(scopeOption);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string? scopeText = parseResult.GetValue(scopeOption);
      return runner.Read(call, openSystem => List(openSystem, scopeText));
    });

    return command;
  }

  private Command BuildTargets()
  {
    CliCommand command = new CliCommand(
      TargetsName,
      CliText.LinkTargetsCommand,
      CliText.LinkTargetsResult,
      ResultFields.LinkTargets,
      CommandFailures.Read);

    command.Add(sourceArgument);
    command.Add(pointOption);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string sourceText = parseResult.GetRequiredValue(sourceArgument);
      string pointText = parseResult.GetRequiredValue(pointOption);
      return runner.Read(call, openSystem => Targets(openSystem, sourceText, pointText));
    });

    return command;
  }

  // Add and remove take the same link: its two ends, its two points and its pattern.
  private Command BuildAddOrRemove(
    string name,
    string description,
    string result,
    IReadOnlyList<ResultField> resultFields)
  {
    Argument<string> sourceArgument = new Argument<string>(SourceArgumentName) { Description = CliText.LinkSourceArgument };
    Argument<string> targetArgument = new Argument<string>(TargetArgumentName) { Description = CliText.LinkTargetArgument };
    Option<string> sourcePointOption = RequiredOption(OptionNames.SourcePoint, CliText.SourcePointOption);
    Option<string> targetPointOption = RequiredOption(OptionNames.TargetPoint, CliText.TargetPointOption);
    Option<string> patternOption = RequiredOption(OptionNames.Pattern, CliText.PatternOption);
    bool isAdd = name == CommandNames.Add;

    CliCommand command = new CliCommand(
      name,
      description,
      result,
      resultFields,
      CommandFailures.Change);

    command.Add(sourceArgument);
    command.Add(targetArgument);
    command.Add(sourcePointOption);
    command.Add(targetPointOption);
    command.Add(patternOption);
    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string source = parseResult.GetRequiredValue(sourceArgument);
      string sourcePoint = parseResult.GetRequiredValue(sourcePointOption);
      string target = parseResult.GetRequiredValue(targetArgument);
      string targetPoint = parseResult.GetRequiredValue(targetPointOption);
      string pattern = parseResult.GetRequiredValue(patternOption);
      LinkText link = new LinkText(source, sourcePoint, target, targetPoint, pattern);

      if (isAdd)
      {
        return runner.Change(
          call,
          openSystem => openSystem.AddIntegration(Parse(openSystem, link)),
          openSystem => Added(openSystem, link));
      }

      return runner.Change(
        call,
        openSystem => openSystem.RemoveIntegration(Parse(openSystem, link)),
        openSystem => new EmptyOutput());
    });

    return command;
  }

  private Command BuildRevert()
  {
    Argument<string> sourceArgument = new Argument<string>(SourceArgumentName) { Description = CliText.LinkSourceArgument };
    Argument<string> targetArgument = new Argument<string>(TargetArgumentName) { Description = CliText.LinkTargetArgument };
    Option<string> sourcePointOption = RequiredOption(OptionNames.SourcePoint, CliText.SourcePointOption);
    Option<string> targetPointOption = RequiredOption(OptionNames.TargetPoint, CliText.TargetPointOption);
    Option<string> patternOption = RequiredOption(OptionNames.Pattern, CliText.PatternOption);

    CliCommand command = new RevertVerb(options, runner).Build(
      CliText.LinkRevertCommand,
      (parseResult, openSystem) =>
      {
        LinkText link = new LinkText(
          parseResult.GetRequiredValue(sourceArgument),
          parseResult.GetRequiredValue(sourcePointOption),
          parseResult.GetRequiredValue(targetArgument),
          parseResult.GetRequiredValue(targetPointOption),
          parseResult.GetRequiredValue(patternOption));
        return PlanItemRef.ForLink(Parse(openSystem, link));
      },
      sourceArgument,
      targetArgument);
    command.Add(sourcePointOption);
    command.Add(targetPointOption);
    command.Add(patternOption);
    return command;
  }

  private static Option<string> RequiredOption(string name, string description)
  {
    return new Option<string>(name)
    {
      Description = description,
      Required = true,
    };
  }

  private static IntegrationRef Parse(IOpenSystem openSystem, LinkText link)
  {
    return link.Parse(openSystem.Current.Id, node => CodeBoxes.LinkKindOf(openSystem, node));
  }

  // A link between code isn't one of the system's links, so it's answered as it was given.
  private static SingleLinkOutput Added(IOpenSystem openSystem, LinkText link)
  {
    IntegrationRef added = Parse(openSystem, link);
    IntegrationDto? integration = openSystem.Current.Integrations.FirstOrDefault(candidate => candidate.Link == added);
    if (integration is null)
    {
      string patternName = openSystem.IntegrationPatterns
        .Where(pattern => pattern.Id == added.PatternId)
        .Select(pattern => pattern.Name)
        .FirstOrDefault(added.PatternId.Value);

      integration = new IntegrationDto(added, patternName, false);
    }

    return new SingleLinkOutput(OutputMapper.LinkOf(integration));
  }

  private static LinksOutput List(IOpenSystem openSystem, string? scopeText)
  {
    IEnumerable<IntegrationDto> integrations = openSystem.Current.Integrations;
    if (scopeText is not null)
    {
      CodeScopeRef scope = ScopeText.ParseScope(scopeText);
      integrations = integrations.Where(integration => IsIn(integration.Link.Source, scope) || IsIn(integration.Link.Target, scope));
    }

    List<LinkOutput> links = integrations.Select(OutputMapper.LinkOf).ToList();
    return new LinksOutput(links);
  }

  private static LinkTargetsOutput Targets(IOpenSystem openSystem, string sourceText, string pointText)
  {
    ItemId systemId = openSystem.Current.Id;
    LinkEndRef source = ScopeText.ParseLinkEnd(sourceText, systemId, node => CodeBoxes.LinkKindOf(openSystem, node));
    ItemId pointId = ItemId.Parse(pointText);
    LinkTargetsDto targets = openSystem.LinkTargetsFor(source, pointId);

    List<LinkTargetOutput> outputs = new List<LinkTargetOutput>();
    foreach (KeyValuePair<ItemId, LinkTargetDto> target in targets.Targets)
    {
      LinkEndRef targetEnd = TargetEndOf(source, target.Key, systemId);
      string item = ScopeText.Format(targetEnd);
      outputs.Add(OutputMapper.LinkTargetOf(item, target.Value));
    }

    foreach (KeyValuePair<CodeBoxRef, LinkTargetDto> target in targets.CodeTargets ?? new Dictionary<CodeBoxRef, LinkTargetDto>())
    {
      outputs.Add(OutputMapper.LinkTargetOf(ScopeText.Format(target.Key), target.Value));
    }

    return new LinkTargetsOutput(outputs);
  }

  // Core names each target by ID: a build unit in the source's component, a region, or a system.
  private static LinkEndRef TargetEndOf(LinkEndRef source, ItemId targetId, ItemId systemId)
  {
    if (source.Kind == ItemKind.BuildUnit)
    {
      return LinkEndRef.ForBuildUnit(source.ComponentId!, targetId);
    }

    if (source.Kind == ItemKind.Region)
    {
      return LinkEndRef.ForRegion(targetId);
    }

    if (targetId == systemId)
    {
      return LinkEndRef.ForSystem(targetId);
    }

    return LinkEndRef.ForExternalSystem(targetId);
  }

  private static bool IsIn(LinkEndRef end, CodeScopeRef scope)
  {
    if (scope.Box is CodeBoxRef box)
    {
      return IsInBox(end, box);
    }

    if (scope.ComponentId is ItemId componentId)
    {
      return end.ComponentId == componentId || end.CodeOwner?.BuildUnit?.ComponentId == componentId;
    }

    return true;
  }

  private static bool IsInBox(LinkEndRef end, CodeBoxRef box)
  {
    if (box.Owner.RegionId is ItemId regionId)
    {
      return end == LinkEndRef.ForRegion(regionId);
    }

    if (box.Owner.BuildUnit is BuildUnitRef buildUnit && box.Key is null)
    {
      bool isTheBuildUnit = end.Kind == ItemKind.BuildUnit && end.ComponentId == buildUnit.ComponentId && end.Id == buildUnit.Id;
      return isTheBuildUnit || end.CodeOwner == box.Owner;
    }

    if (end.CodeOwner != box.Owner)
    {
      return false;
    }

    return box.Key is null || end.CodeKey == box.Key;
  }
}
