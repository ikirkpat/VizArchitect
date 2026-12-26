using System.CommandLine;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// The <c>build-unit</c> commands.
/// </summary>
public sealed class BuildUnitCommands
{
  private const string GroupName = "build-unit";
  private const string ComponentArgumentName = "component";
  private const string MoveName = "move";
  private const string ToOptionName = "--to";

  private readonly CliOptions options;
  private readonly SystemFolderRunner runner;

  /// <summary>
  /// Creates the commands' builder.
  /// </summary>
  public BuildUnitCommands(CliOptions options, SystemFolderRunner runner)
  {
    this.options = options;
    this.runner = runner;
  }

  /// <summary>
  /// Builds the <c>build-unit</c> group and its commands.
  /// </summary>
  public Command Build()
  {
    Command group = new Command(GroupName, CliText.BuildUnitGroup);
    group.Add(BuildList());
    group.Add(BuildAdd());
    group.Add(BuildEdit());
    group.Add(BuildRemove());
    group.Add(BuildMove());
    group.Add(BuildRevert());
    return group;
  }

  private Command BuildList()
  {
    Option<string?> componentOption = new Option<string?>("--component") { Description = CliText.ComponentFilterOption };

    CliCommand command = new CliCommand(

      CommandNames.List,

      CliText.BuildUnitListCommand,

      CliText.BuildUnitListResult,

      ResultFields.BuildUnits,

      CommandFailures.Read);

    command.Add(componentOption);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string? componentText = parseResult.GetValue(componentOption);
      return runner.Read(call, openSystem => List(openSystem, componentText));
    });

    return command;
  }

  private Command BuildAdd()
  {
    Argument<string> componentArgument = ComponentArgument();
    Argument<string> idArgument = ItemOptions.IdArgument();
    Option<string?> nameOption = ItemOptions.Name(true);
    Option<string?> descriptionOption = ItemOptions.Description();
    Option<string?> codePathOption = CodePathOption();
    Option<string?> adapterOption = AdapterOption();

    CliCommand command = new CliCommand(

      CommandNames.Add,

      CliText.BuildUnitAddCommand,

      CliText.BuildUnitResult,

      ResultFields.BuildUnit,

      CommandFailures.Change);

    command.Add(componentArgument);
    command.Add(idArgument);
    command.Add(nameOption);
    command.Add(descriptionOption);
    command.Add(codePathOption);
    command.Add(adapterOption);
    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string componentText = parseResult.GetRequiredValue(componentArgument);
      string idText = parseResult.GetRequiredValue(idArgument);
      string name = parseResult.GetRequiredValue(nameOption)!;
      string? descriptionText = parseResult.GetValue(descriptionOption);
      string? codePathText = parseResult.GetValue(codePathOption);
      string? adapterText = parseResult.GetValue(adapterOption);

      return runner.Change(
        call,
        openSystem =>
        {
          ItemId componentId = ItemId.Parse(componentText);
          ItemId id = ItemId.Parse(idText);
          string? description = OptionalText.Of(descriptionText);
          CodePath? codePath = CodePathOf(openSystem, codePathText, null);
          ItemId? adapterId = AdapterOf(adapterText, null);
          openSystem.AddBuildUnit(componentId, id, name, description, codePath, adapterId);
        },
        openSystem => Answer(openSystem, componentText, idText));
    });

    return command;
  }

  private Command BuildEdit()
  {
    Argument<string> componentArgument = ComponentArgument();
    Argument<string> idArgument = ItemOptions.IdArgument();
    Option<string?> newIdOption = ItemOptions.NewId();
    Option<string?> nameOption = ItemOptions.Name(false);
    Option<string?> descriptionOption = ItemOptions.Description();
    Option<string?> codePathOption = CodePathOption();
    Option<string?> adapterOption = AdapterOption();

    CliCommand command = new CliCommand(

      CommandNames.Edit,

      CliText.BuildUnitEditCommand,

      CliText.BuildUnitResult,

      ResultFields.BuildUnit,

      CommandFailures.Change);

    command.Add(componentArgument);
    command.Add(idArgument);
    command.Add(newIdOption);
    command.Add(nameOption);
    command.Add(descriptionOption);
    command.Add(codePathOption);
    command.Add(adapterOption);
    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string componentText = parseResult.GetRequiredValue(componentArgument);
      string idText = parseResult.GetRequiredValue(idArgument);
      string finalIdText = parseResult.GetValue(newIdOption) ?? idText;
      string? name = parseResult.GetValue(nameOption);
      string? descriptionText = parseResult.GetValue(descriptionOption);
      string? codePathText = parseResult.GetValue(codePathOption);
      string? adapterText = parseResult.GetValue(adapterOption);

      return runner.Change(
        call,
        openSystem =>
        {
          ItemId componentId = ItemId.Parse(componentText);
          ItemId currentId = ItemId.Parse(idText);
          ItemId id = ItemId.Parse(finalIdText);
          BuildUnitDto current = Find(openSystem, componentId, currentId);
          string? description = OptionalText.Edited(descriptionText, current.Description);
          CodePath? codePath = CodePathOf(openSystem, codePathText, current.CodePath);
          ItemId? adapterId = AdapterOf(adapterText, current.LanguageAdapterId);
          openSystem.EditBuildUnit(componentId, currentId, id, name ?? current.Name, description, codePath, adapterId);
        },
        openSystem => Answer(openSystem, componentText, finalIdText));
    });

    return command;
  }

  private Command BuildRevert()
  {
    Argument<string> componentArgument = ComponentArgument();
    Argument<string> idArgument = ItemOptions.IdArgument();
    return new RevertVerb(options, runner).Build(
      CliText.BuildUnitRevertCommand,
      (parseResult, openSystem) => PlanItemRef.ForBuildUnit(
        ItemId.Parse(parseResult.GetRequiredValue(componentArgument)),
        ItemId.Parse(parseResult.GetRequiredValue(idArgument))),
      componentArgument,
      idArgument);
  }

  private Command BuildRemove()
  {
    Argument<string> componentArgument = ComponentArgument();
    Argument<string> idArgument = ItemOptions.IdArgument();

    CliCommand command = new CliCommand(

      CommandNames.Remove,

      CliText.BuildUnitRemoveCommand,

      CliText.EmptyResult,

      ResultFields.Empty,

      CommandFailures.Change);

    command.Add(componentArgument);
    command.Add(idArgument);
    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string componentText = parseResult.GetRequiredValue(componentArgument);
      string idText = parseResult.GetRequiredValue(idArgument);

      return runner.Change(
        call,
        openSystem =>
        {
          ItemId componentId = ItemId.Parse(componentText);
          ItemId id = ItemId.Parse(idText);
          openSystem.RemoveBuildUnit(componentId, id);
        },
        openSystem => new EmptyOutput());
    });

    return command;
  }

  private Command BuildMove()
  {
    Argument<string> componentArgument = ComponentArgument();
    Argument<string> idArgument = ItemOptions.IdArgument();
    Option<string> toOption = new Option<string>(ToOptionName)
    {
      Description = CliText.MoveToOption,
      Required = true,
    };

    CliCommand command = new CliCommand(
      MoveName,
      CliText.BuildUnitMoveCommand,
      CliText.BuildUnitMovedResult,
      ResultFields.MovedBuildUnit,
      CommandFailures.Change);

    command.Add(componentArgument);
    command.Add(idArgument);
    command.Add(toOption);
    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string componentText = parseResult.GetRequiredValue(componentArgument);
      string idText = parseResult.GetRequiredValue(idArgument);
      string toText = parseResult.GetRequiredValue(toOption);
      IReadOnlyList<DroppedPlacementOutput> dropped = Array.Empty<DroppedPlacementOutput>();

      return runner.Change(
        call,
        openSystem =>
        {
          ItemId componentId = ItemId.Parse(componentText);
          ItemId id = ItemId.Parse(idText);
          ItemId toComponentId = ItemId.Parse(toText);
          BuildUnitRef moved = new BuildUnitRef(componentId, id);
          CodeBoxRef node = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(componentId, id));
          CodeBoxRef toComponent = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(toComponentId));
          dropped = MoveReports.DroppedByMove(openSystem, new[] { node }, toComponent);
          openSystem.MoveBuildUnits(new[] { moved }, toComponentId);
        },
        openSystem => new MovedBuildUnitOutput(Answer(openSystem, toText, idText).BuildUnit, dropped));
    });

    return command;
  }

  private static Argument<string> ComponentArgument()
  {
    return new Argument<string>(ComponentArgumentName) { Description = CliText.ComponentArgument };
  }

  private static Option<string?> CodePathOption() => new Option<string?>("--code-path") { Description = CliText.CodePathOption };

  private static Option<string?> AdapterOption() => new Option<string?>("--adapter") { Description = CliText.AdapterOption };

  private static BuildUnitsOutput List(IOpenSystem openSystem, string? componentText)
  {
    IEnumerable<ComponentDto> components = openSystem.Current.Components;
    if (componentText is not null)
    {
      ItemId componentId = ItemId.Parse(componentText);
      components = components.Where(component => component.Id == componentId);
    }

    List<BuildUnitOutput> buildUnits = components
      .SelectMany(component => component.BuildUnits)
      .Select(OutputMapper.BuildUnitOf)
      .ToList();

    return new BuildUnitsOutput(buildUnits);
  }

  // Left out keeps the current path; blank means none; anything else goes through the code location.
  private static CodePath? CodePathOf(IOpenSystem openSystem, string? text, CodePath? current)
  {
    if (text is null)
    {
      return current;
    }

    if (string.IsNullOrWhiteSpace(text))
    {
      return null;
    }

    return openSystem.CodePathFor(text);
  }

  private static ItemId? AdapterOf(string? text, ItemId? current)
  {
    if (text is null)
    {
      return current;
    }

    if (string.IsNullOrWhiteSpace(text))
    {
      return null;
    }

    return ItemId.Parse(text);
  }

  private static SingleBuildUnitOutput Answer(IOpenSystem openSystem, string componentText, string idText)
  {
    ItemId componentId = ItemId.Parse(componentText);
    ItemId id = ItemId.Parse(idText);
    BuildUnitDto buildUnit = Find(openSystem, componentId, id);
    return new SingleBuildUnitOutput(OutputMapper.BuildUnitOf(buildUnit));
  }

  private static BuildUnitDto Find(IOpenSystem openSystem, ItemId componentId, ItemId id)
  {
    return openSystem.Current.Components
      .Where(component => component.Id == componentId)
      .SelectMany(component => component.BuildUnits)
      .FirstOrDefault(buildUnit => buildUnit.Id == id)
      ?? throw new DomainRuleException(string.Format(CliText.NoBuildUnitFormat, componentId, id));
  }
}
