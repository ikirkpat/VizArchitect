using System.CommandLine;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// The <c>system</c> commands: <c>show</c>, <c>create</c> and <c>edit</c>.
/// </summary>
public sealed class SystemCommands
{
  private const string GroupName = "system";
  private const string CreateName = "create";
  private const string FolderArgumentName = "folder";

  private readonly CliOptions options;
  private readonly SystemFolderRunner runner;
  private readonly ISystemSessions sessions;

  /// <summary>
  /// Creates the commands' builder.
  /// </summary>
  public SystemCommands(CliOptions options, SystemFolderRunner runner, ISystemSessions sessions)
  {
    this.options = options;
    this.runner = runner;
    this.sessions = sessions;
  }

  /// <summary>
  /// Builds the <c>system</c> group and its commands.
  /// </summary>
  public Command Build()
  {
    Command group = new Command(GroupName, CliText.SystemGroup);
    group.Add(BuildShow());
    group.Add(BuildCreate());
    group.Add(BuildEdit());
    return group;
  }

  private Command BuildShow()
  {
    CliCommand command = new CliCommand(
      CommandNames.Show,
      CliText.SystemShowCommand,
      CliText.SystemResult,
      ResultFields.System,
      CommandFailures.Read);

    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      return runner.Read(call, OutputMapper.SystemOf);
    });

    return command;
  }

  private Command BuildCreate()
  {
    Argument<string> folderArgument = new Argument<string>(FolderArgumentName) { Description = CliText.NewSystemFolderArgument };
    Option<string?> idOption = ItemOptions.Id(true);
    Option<string?> nameOption = ItemOptions.Name(true);
    Option<string?> descriptionOption = ItemOptions.Description();

    CliCommand command = new CliCommand(

      CreateName,

      CliText.SystemCreateCommand,

      CliText.SystemResult,

      ResultFields.System,

      CommandFailures.Create);

    command.Add(folderArgument);
    command.Add(idOption);
    command.Add(nameOption);
    command.Add(descriptionOption);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string folderText = parseResult.GetRequiredValue(folderArgument);
      string id = parseResult.GetRequiredValue(idOption)!;
      string name = parseResult.GetRequiredValue(nameOption)!;
      string? descriptionText = parseResult.GetValue(descriptionOption);
      string? description = OptionalText.Of(descriptionText);
      return Create(call, folderText, id, name, description);
    });

    return command;
  }

  private Command BuildEdit()
  {
    Option<string?> idOption = ItemOptions.Id(false);
    Option<string?> nameOption = ItemOptions.Name(false);
    Option<string?> descriptionOption = ItemOptions.Description();

    CliCommand command = new CliCommand(

      CommandNames.Edit,

      CliText.SystemEditCommand,

      CliText.SystemResult,

      ResultFields.System,

      CommandFailures.Change);

    command.Add(idOption);
    command.Add(nameOption);
    command.Add(descriptionOption);
    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string? idText = parseResult.GetValue(idOption);
      string? name = parseResult.GetValue(nameOption);
      string? descriptionText = parseResult.GetValue(descriptionOption);
      return runner.Change(
        call,
        openSystem => EditSystemDetails(openSystem, idText, name, descriptionText),
        OutputMapper.SystemOf);
    });

    return command;
  }

  private static void EditSystemDetails(IOpenSystem openSystem, string? idText, string? name, string? descriptionText)
  {
    SystemDto current = openSystem.Current;
    ItemId id = current.Id;
    if (idText is not null)
    {
      id = ItemId.Parse(idText);
    }

    string? description = OptionalText.Edited(descriptionText, current.Description);
    openSystem.EditSystemDetails(id, name ?? current.Name, description);
  }

  private Task<int> Create(CommandCall call, string folderText, string id, string name, string? description)
  {
    string folderPath = runner.FullPathOf(folderText);

    return runner.Run(call, async () =>
    {
      FolderCheckDto check = sessions.CheckFolder(folderPath);
      if (!check.IsUsable)
      {
        throw new DomainRuleException(check.Reason ?? string.Empty);
      }

      IOpenSystem openSystem = sessions.CreateNew(id, name, description);
      try
      {
        await openSystem.Save(folderPath);
        return OutputMapper.SystemOf(openSystem);
      }
      finally
      {
        openSystem.Close();
      }
    });
  }
}
