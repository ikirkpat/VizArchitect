using System.CommandLine;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// The <c>external-system</c> commands.
/// </summary>
public sealed class ExternalSystemCommands
{
  private const string GroupName = "external-system";

  private readonly CliOptions options;
  private readonly SystemFolderRunner runner;

  /// <summary>
  /// Creates the commands' builder.
  /// </summary>
  public ExternalSystemCommands(CliOptions options, SystemFolderRunner runner)
  {
    this.options = options;
    this.runner = runner;
  }

  /// <summary>
  /// Builds the <c>external-system</c> group and its commands.
  /// </summary>
  public Command Build()
  {
    Command group = new Command(GroupName, CliText.ExternalSystemGroup);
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
      CliText.ExternalSystemListCommand,
      CliText.ExternalSystemListResult,
      ResultFields.ExternalSystems,
      CommandFailures.Read);

    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      return runner.Read(call, openSystem =>
      {
        List<ExternalSystemOutput> externalSystems = openSystem.Current.ExternalSystems.Select(OutputMapper.ExternalSystemOf).ToList();
        return new ExternalSystemsOutput(externalSystems);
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

      CliText.ExternalSystemAddCommand,

      CliText.ExternalSystemResult,

      ResultFields.ExternalSystem,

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
        openSystem => openSystem.AddExternalSystem(ItemId.Parse(idText), name, description),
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

      CliText.ExternalSystemEditCommand,

      CliText.ExternalSystemResult,

      ResultFields.ExternalSystem,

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
      string finalIdText = parseResult.GetValue(newIdOption) ?? idText;
      string? name = parseResult.GetValue(nameOption);
      string? descriptionText = parseResult.GetValue(descriptionOption);

      return runner.Change(
        call,
        openSystem =>
        {
          ItemId currentId = ItemId.Parse(idText);
          ItemId id = ItemId.Parse(finalIdText);
          ExternalSystemDto current = Find(openSystem, currentId);
          string? description = OptionalText.Edited(descriptionText, current.Description);
          openSystem.EditExternalSystem(currentId, id, name ?? current.Name, description);
        },
        openSystem => Answer(openSystem, finalIdText));
    });

    return command;
  }

  private Command BuildRevert()
  {
    Argument<string> idArgument = ItemOptions.IdArgument();
    return new RevertVerb(options, runner).Build(
      CliText.ExternalSystemRevertCommand,
      (parseResult, openSystem) => PlanItemRef.ForExternalSystem(ItemId.Parse(parseResult.GetRequiredValue(idArgument))),
      idArgument);
  }

  private Command BuildRemove()
  {
    Argument<string> idArgument = ItemOptions.IdArgument();

    CliCommand command = new CliCommand(

      CommandNames.Remove,

      CliText.ExternalSystemRemoveCommand,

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
        openSystem => openSystem.RemoveExternalSystem(ItemId.Parse(idText)),
        openSystem => new EmptyOutput());
    });

    return command;
  }

  private static SingleExternalSystemOutput Answer(IOpenSystem openSystem, string idText)
  {
    ItemId id = ItemId.Parse(idText);
    ExternalSystemDto externalSystem = Find(openSystem, id);
    return new SingleExternalSystemOutput(OutputMapper.ExternalSystemOf(externalSystem));
  }

  private static ExternalSystemDto Find(IOpenSystem openSystem, ItemId id)
  {
    return openSystem.Current.ExternalSystems.FirstOrDefault(externalSystem => externalSystem.Id == id)
      ?? throw new DomainRuleException(string.Format(CliText.NoExternalSystemFormat, id));
  }
}
