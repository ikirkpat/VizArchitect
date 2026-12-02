using System.CommandLine;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// The <c>component</c> commands.
/// </summary>
public sealed class ComponentCommands
{
  private const string GroupName = "component";

  private readonly CliOptions options;
  private readonly SystemFolderRunner runner;

  /// <summary>
  /// Creates the commands' builder.
  /// </summary>
  public ComponentCommands(CliOptions options, SystemFolderRunner runner)
  {
    this.options = options;
    this.runner = runner;
  }

  /// <summary>
  /// Builds the <c>component</c> group and its commands.
  /// </summary>
  public Command Build()
  {
    Command group = new Command(GroupName, CliText.ComponentGroup);
    group.Add(BuildList());
    group.Add(BuildAdd());
    group.Add(BuildEdit());
    group.Add(BuildRemove());
    group.Add(BuildRevert());
    return group;
  }

  private Command BuildList()
  {
    CliCommand command = new CliCommand(
      CommandNames.List,
      CliText.ComponentListCommand,
      CliText.ComponentListResult,
      ResultFields.Components,
      CommandFailures.Read);

    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      return runner.Read(call, openSystem =>
      {
        List<ComponentOutput> components = openSystem.Current.Components.Select(OutputMapper.ComponentOf).ToList();
        return new ComponentsOutput(components);
      });
    });

    return command;
  }

  private Command BuildAdd()
  {
    Argument<string> idArgument = ItemOptions.IdArgument();
    Option<string?> nameOption = ItemOptions.Name(true);
    Option<string?> descriptionOption = ItemOptions.Description();

    CliCommand command = new CliCommand(

      CommandNames.Add,

      CliText.ComponentAddCommand,

      CliText.ComponentResult,

      ResultFields.Component,

      CommandFailures.Change);

    command.Add(idArgument);
    command.Add(nameOption);
    command.Add(descriptionOption);
    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string idText = parseResult.GetRequiredValue(idArgument);
      string name = parseResult.GetRequiredValue(nameOption)!;
      string? descriptionText = parseResult.GetValue(descriptionOption);
      string? description = OptionalText.Of(descriptionText);

      return runner.Change(
        call,
        openSystem => openSystem.AddComponent(ItemId.Parse(idText), name, description),
        openSystem => Answer(openSystem, idText));
    });

    return command;
  }

  private Command BuildEdit()
  {
    Argument<string> idArgument = ItemOptions.IdArgument();
    Option<string?> newIdOption = ItemOptions.NewId();
    Option<string?> nameOption = ItemOptions.Name(false);
    Option<string?> descriptionOption = ItemOptions.Description();

    CliCommand command = new CliCommand(

      CommandNames.Edit,

      CliText.ComponentEditCommand,

      CliText.ComponentResult,

      ResultFields.Component,

      CommandFailures.Change);

    command.Add(idArgument);
    command.Add(newIdOption);
    command.Add(nameOption);
    command.Add(descriptionOption);
    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string idText = parseResult.GetRequiredValue(idArgument);
      string? newIdText = parseResult.GetValue(newIdOption);
      string? name = parseResult.GetValue(nameOption);
      string? descriptionText = parseResult.GetValue(descriptionOption);

      string finalIdText = newIdText ?? idText;

      return runner.Change(
        call,
        openSystem =>
        {
          ItemId currentId = ItemId.Parse(idText);
          ItemId newId = ItemId.Parse(finalIdText);
          ComponentDto current = Find(openSystem, currentId);
          string? description = OptionalText.Edited(descriptionText, current.Description);
          openSystem.EditComponent(currentId, newId, name ?? current.Name, description);
        },
        openSystem => Answer(openSystem, finalIdText));
    });

    return command;
  }

  private Command BuildRemove()
  {
    Argument<string> idArgument = ItemOptions.IdArgument();

    CliCommand command = new CliCommand(

      CommandNames.Remove,

      CliText.ComponentRemoveCommand,

      CliText.EmptyResult,

      ResultFields.Empty,

      CommandFailures.Change);

    command.Add(idArgument);
    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string idText = parseResult.GetRequiredValue(idArgument);
      return runner.Change(
        call,
        openSystem => openSystem.RemoveComponent(ItemId.Parse(idText)),
        openSystem => new EmptyOutput());
    });

    return command;
  }

  private Command BuildRevert()
  {
    Argument<string> idArgument = ItemOptions.IdArgument();
    return new RevertVerb(options, runner).Build(
      CliText.ComponentRevertCommand,
      (parseResult, openSystem) => PlanItemRef.ForComponent(ItemId.Parse(parseResult.GetRequiredValue(idArgument))),
      idArgument);
  }

  private static SingleComponentOutput Answer(IOpenSystem openSystem, string idText)
  {
    ItemId id = ItemId.Parse(idText);
    ComponentDto component = Find(openSystem, id);
    return new SingleComponentOutput(OutputMapper.ComponentOf(component));
  }

  private static ComponentDto Find(IOpenSystem openSystem, ItemId id)
  {
    return openSystem.Current.Components.FirstOrDefault(component => component.Id == id)
      ?? throw new DomainRuleException(string.Format(CliText.NoComponentFormat, id));
  }
}
