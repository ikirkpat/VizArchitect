using System.CommandLine;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// The <c>comment</c> commands: threads of notes in a plan. They work only under a plan, and a
/// write goes straight to the plan file: no edit lock, no <c>--session</c> and no save.
/// </summary>
public sealed class CommentCommands
{
  private const string GroupName = "comment";
  private const string TargetsArgumentName = "targets";
  private const string ThreadArgumentName = "thread";
  private const string NoteArgumentName = "note";
  private const string ReplyName = "reply";

  private readonly CliOptions options;
  private readonly SystemFolderRunner runner;

  /// <summary>
  /// Creates the commands' builder.
  /// </summary>
  public CommentCommands(CliOptions options, SystemFolderRunner runner)
  {
    this.options = options;
    this.runner = runner;
  }

  /// <summary>
  /// Builds the <c>comment</c> group and its commands.
  /// </summary>
  public Command Build()
  {
    Command group = new Command(GroupName, CliText.CommentGroup);
    group.Add(BuildList());
    group.Add(BuildShow());
    group.Add(BuildAdd());
    group.Add(BuildReply());
    group.Add(BuildEdit());
    group.Add(BuildRemove());
    return group;
  }

  private Command BuildList()
  {
    Option<string?> onOption = new Option<string?>(OptionNames.On) { Description = CliText.CommentOnOption };
    Option<bool> waitingOption = new Option<bool>(OptionNames.Waiting) { Description = CliText.CommentWaitingOption };
    CliCommand command = new CliCommand(
      CommandNames.List,
      CliText.CommentListCommand,
      CliText.CommentListResult,
      ResultFields.ThreadList,
      CommandFailures.Notes);

    command.Add(onOption);
    command.Add(waitingOption);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string? onText = parseResult.GetValue(onOption);
      bool isWaiting = parseResult.GetValue(waitingOption);
      return runner.Read(call, openSystem =>
      {
        NoteTargetRef? on = onText is null ? null : TargetOf(openSystem, onText);
        ThreadFilter filter = new ThreadFilter(on, isWaiting);
        IReadOnlyList<ThreadDto> threads = openSystem.Threads(filter);
        return OutputMapper.ThreadListOf(threads);
      });
    });

    return command;
  }

  private Command BuildShow()
  {
    Argument<string> threadArgument = ThreadArgument();
    CliCommand command = new CliCommand(
      CommandNames.Show,
      CliText.CommentShowCommand,
      CliText.CommentShowResult,
      ResultFields.Thread,
      CommandFailures.Notes);

    command.Add(threadArgument);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string threadId = parseResult.GetRequiredValue(threadArgument).Trim();
      return runner.Read(call, openSystem => OutputMapper.ThreadOf(openSystem.Thread(threadId)));
    });

    return command;
  }

  private Command BuildAdd()
  {
    Argument<string[]> targetsArgument = new Argument<string[]>(TargetsArgumentName)
    {
      Description = CliText.CommentTargetsArgument,
      Arity = ArgumentArity.ZeroOrMore,
    };
    Option<string> messageOption = MessageOption();
    Option<bool> insideOption = new Option<bool>(OptionNames.Inside) { Description = CliText.CommentInsideOption };

    CliCommand command = WriteCommand(CommandNames.Add, CliText.CommentAddCommand);
    command.Add(targetsArgument);
    command.Add(messageOption);
    command.Add(insideOption);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string[] targetTexts = parseResult.GetValue(targetsArgument) ?? Array.Empty<string>();
      string message = parseResult.GetRequiredValue(messageOption);
      bool isInside = parseResult.GetValue(insideOption);
      return runner.ChangeNotes(
        call,
        openSystem =>
        {
          ThreadPlaceDto place = PlaceOf(openSystem, targetTexts, isInside);
          return openSystem.StartThread(place, message);
        },
        openSystem => new EmptyOutput());
    });

    return command;
  }

  private Command BuildReply()
  {
    Argument<string> threadArgument = ThreadArgument();
    Option<string> messageOption = MessageOption();

    CliCommand command = WriteCommand(ReplyName, CliText.CommentReplyCommand);
    command.Add(threadArgument);
    command.Add(messageOption);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string threadId = parseResult.GetRequiredValue(threadArgument).Trim();
      string message = parseResult.GetRequiredValue(messageOption);
      return runner.ChangeNotes(call, openSystem => openSystem.Reply(threadId, message), openSystem => new EmptyOutput());
    });

    return command;
  }

  private Command BuildEdit()
  {
    Argument<string> threadArgument = ThreadArgument();
    Argument<string> noteArgument = NoteArgument();
    Option<string> messageOption = MessageOption();

    CliCommand command = WriteCommand(CommandNames.Edit, CliText.CommentEditCommand);
    command.Add(threadArgument);
    command.Add(noteArgument);
    command.Add(messageOption);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string threadId = parseResult.GetRequiredValue(threadArgument).Trim();
      string noteId = parseResult.GetRequiredValue(noteArgument).Trim();
      string message = parseResult.GetRequiredValue(messageOption);
      return runner.ChangeNotes(call, openSystem => openSystem.EditNote(threadId, noteId, message), openSystem => new EmptyOutput());
    });

    return command;
  }

  private Command BuildRemove()
  {
    Argument<string> threadArgument = ThreadArgument();
    Argument<string> noteArgument = NoteArgument();

    CliCommand command = WriteCommand(CommandNames.Remove, CliText.CommentRemoveCommand);
    command.Add(threadArgument);
    command.Add(noteArgument);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string threadId = parseResult.GetRequiredValue(threadArgument).Trim();
      string noteId = parseResult.GetRequiredValue(noteArgument).Trim();
      return runner.ChangeNotes(call, openSystem => openSystem.RemoveNote(threadId, noteId), openSystem => new EmptyOutput());
    });

    return command;
  }

  // A note write answers with nothing and fails as notes do.
  private static CliCommand WriteCommand(string name, string description)
  {
    return new CliCommand(name, description, CliText.EmptyResult, ResultFields.Empty, CommandFailures.Notes);
  }

  private static Argument<string> ThreadArgument()
  {
    return new Argument<string>(ThreadArgumentName) { Description = CliText.ThreadArgument };
  }

  private static Argument<string> NoteArgument()
  {
    return new Argument<string>(NoteArgumentName) { Description = CliText.NoteArgument };
  }

  private static Option<string> MessageOption()
  {
    return new Option<string>(OptionNames.Message)
    {
      Description = CliText.CommentMessageOption,
      Required = true,
    };
  }

  private static ThreadPlaceDto PlaceOf(IOpenSystem openSystem, IReadOnlyList<string> targetTexts, bool isInside)
  {
    List<NoteTargetRef> targets = targetTexts.Select(text => TargetOf(openSystem, text)).ToList();
    return ScopeText.PlaceOf(targets, isInside);
  }

  // Code nodes are named by their kind, which only the open system knows.
  private static NoteTargetRef TargetOf(IOpenSystem openSystem, string text)
  {
    ItemId systemId = openSystem.Current.Id;
    return ScopeText.NoteTargetOf(text, systemId, node => CodeBoxes.ItemKindOf(openSystem, node));
  }
}
