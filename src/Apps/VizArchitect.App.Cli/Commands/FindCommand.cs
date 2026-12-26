using System.CommandLine;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// <c>find</c>: the same search as View → Find.
/// </summary>
public sealed class FindCommand
{
  private const string Name = "find";
  private const string TextArgumentName = "text";

  private readonly CliOptions options;
  private readonly SystemFolderRunner runner;
  private readonly Argument<string> textArgument = new Argument<string>(TextArgumentName) { Description = CliText.FindTextArgument };
  private readonly Option<string?> scopeOption = new Option<string?>(OptionNames.Scope) { Description = CliText.FindScopeOption };
  private readonly Option<bool> everywhereOption = new Option<bool>("--everywhere") { Description = CliText.EverywhereOption };

  /// <summary>
  /// Creates the command's builder.
  /// </summary>
  public FindCommand(CliOptions options, SystemFolderRunner runner)
  {
    this.options = options;
    this.runner = runner;
  }

  /// <summary>
  /// Builds <c>find</c>.
  /// </summary>
  public Command Build()
  {
    CliCommand command = new CliCommand(
      Name,
      CliText.FindCommand,
      CliText.FindResult,
      ResultFields.Find,
      CommandFailures.Read);

    command.Add(textArgument);
    command.Add(scopeOption);
    command.Add(everywhereOption);
    command.Add(options.Grouping);
    command.SetAction(parseResult => Find(parseResult));
    return command;
  }

  private Task<int> Find(ParseResult parseResult)
  {
    CommandCall call = options.CallFrom(parseResult);
    string text = parseResult.GetRequiredValue(textArgument);
    string? scopeText = parseResult.GetValue(scopeOption);
    bool searchesEntireSystem = parseResult.GetValue(everywhereOption);

    return runner.Read(call, openSystem =>
    {
      CodeScopeRef? scope = null;
      if (scopeText is not null)
      {
        scope = ScopeText.ParseScope(scopeText);
      }

      CodeGrouping grouping = options.GroupingOf(parseResult, openSystem);
      FindRequest request = new FindRequest(text, scope, searchesEntireSystem, grouping, ShowsRegions: true);
      List<FoundItemOutput> items = openSystem.Find(request).Select(OutputMapper.FoundItemOf).ToList();
      return new FoundItemsOutput(items);
    });
  }
}
