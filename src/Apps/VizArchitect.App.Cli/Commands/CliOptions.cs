using System.CommandLine;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// The options more than one command takes. Each is one shared instance, so every command reads it
/// the same way.
/// </summary>
public sealed class CliOptions
{
  /// <summary>The name of the <see cref="System"/> option.</summary>
  public const string SystemName = "--system";

  /// <summary>The name of the <see cref="Text"/> option.</summary>
  public const string TextName = "--text";

  /// <summary>The name of the <see cref="Session"/> option.</summary>
  public const string SessionName = "--session";

  /// <summary>The name of the <see cref="Plan"/> option.</summary>
  public const string PlanName = "--plan";

  /// <summary>The name of the <see cref="NoPlan"/> option.</summary>
  public const string NoPlanName = "--no-plan";

  /// <summary>The name of the <see cref="Grouping"/> option.</summary>
  public const string GroupingName = "--grouping";

  private readonly Func<string, string?> environment;

  /// <summary>
  /// Creates the shared options.
  /// </summary>
  /// <param name="environment">Reads an environment variable, for the session's token and the plan.</param>
  public CliOptions(Func<string, string?> environment)
  {
    this.environment = environment;

    System = new Option<string?>(SystemName)
    {
      Description = CliText.SystemOption,
      Recursive = true,
    };

    Text = new Option<bool>(TextName)
    {
      Description = CliText.TextOption,
      Recursive = true,
    };

    Session = new Option<string?>(SessionName)
    {
      Description = CliText.SessionOption,
    };

    Plan = new Option<string?>(PlanName)
    {
      Description = CliText.PlanOption,
      Recursive = true,
    };

    NoPlan = new Option<bool>(NoPlanName)
    {
      Description = CliText.NoPlanOption,
      Recursive = true,
    };

    Grouping = new Option<CodeGrouping?>(GroupingName)
    {
      Description = CliText.GroupingOption,
    };
  }

  /// <summary>The system file a command works on; every command takes it.</summary>
  public Option<string?> System { get; }

  /// <summary>Whether to print readable text instead of JSON; every command takes it.</summary>
  public Option<bool> Text { get; }

  /// <summary>The session a change runs in; every command that changes the system takes it.</summary>
  public Option<string?> Session { get; }

  /// <summary>The plan a command runs under; every command takes it.</summary>
  public Option<string?> Plan { get; }

  /// <summary>Whether to run on the actual state, ignoring <c>VIZARCHITECT_PLAN</c>; every command takes it.</summary>
  public Option<bool> NoPlan { get; }

  /// <summary>How build units' code is grouped; every command that shows code takes it.</summary>
  public Option<CodeGrouping?> Grouping { get; }

  /// <summary>
  /// How a command shows build units' code: by <c>--grouping</c> if given, otherwise by the
  /// system's starting grouping, its languages' own.
  /// </summary>
  public CodeGrouping GroupingOf(ParseResult parseResult, IOpenSystem openSystem)
  {
    return parseResult.GetValue(Grouping) ?? openSystem.Current.StartingGrouping;
  }

  /// <summary>
  /// Adds the options every command takes to the root command.
  /// </summary>
  public void AddTo(RootCommand root)
  {
    root.Add(System);
    root.Add(Text);
    root.Add(Plan);
    root.Add(NoPlan);
  }

  /// <summary>
  /// Why the shared options given don't go together, or null when they do: <c>--plan</c> with
  /// <c>--no-plan</c>, or <c>--plan</c> given to a <c>plan</c> command, which names its plan as an
  /// argument. A command validator can't check this, since the options are on the root and a root
  /// validator doesn't run for a subcommand.
  /// </summary>
  public string? MisuseOf(ParseResult parseResult)
  {
    bool hasPlan = parseResult.GetValue(Plan) is not null;
    bool isNoPlan = parseResult.GetValue(NoPlan);
    if (hasPlan && isNoPlan)
    {
      return CliText.PlanWithNoPlanReason;
    }

    bool isPlanCommand = parseResult.CommandResult.Command.Parents
      .OfType<Command>()
      .Any(parent => parent.Name == PlanCommands.GroupName);
    if (hasPlan && isPlanCommand)
    {
      return CliText.PlanOptionWithPlanCommandReason;
    }

    return null;
  }

  /// <summary>
  /// Reads how a command was called: its system file, whether it prints text, where it prints, the
  /// session it runs in, from <c>--session</c> or the environment, and the plan it runs under, from
  /// <c>--plan</c> or the environment unless <c>--no-plan</c> is given.
  /// </summary>
  public CommandCall CallFrom(ParseResult parseResult)
  {
    string? systemFilePath = parseResult.GetValue(System);
    bool isText = parseResult.GetValue(Text);
    TextWriter output = parseResult.InvocationConfiguration.Output;
    TextWriter log = parseResult.InvocationConfiguration.Error;
    string? sessionOption = parseResult.GetValue(Session);
    string? sessionId = SessionToken.From(sessionOption, environment);
    string? planOption = parseResult.GetValue(Plan);
    bool isNoPlan = parseResult.GetValue(NoPlan);
    PlanArgument? plan = PlanChoice.From(planOption, isNoPlan, environment);
    return new CommandCall(systemFilePath, isText, output, log, sessionId, plan);
  }
}
