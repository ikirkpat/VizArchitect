using System.CommandLine;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// The <c>package-group</c> commands.
/// </summary>
public sealed class PackageGroupCommands
{
  private const string GroupName = "package-group";
  private const string PackageNamesArgumentName = "names";

  private readonly CliOptions options;
  private readonly SystemFolderRunner runner;

  /// <summary>
  /// Creates the commands' builder.
  /// </summary>
  public PackageGroupCommands(CliOptions options, SystemFolderRunner runner)
  {
    this.options = options;
    this.runner = runner;
  }

  /// <summary>
  /// Builds the <c>package-group</c> group and its commands.
  /// </summary>
  public Command Build()
  {
    Command group = new Command(GroupName, CliText.PackageGroupsGroup);
    group.Add(BuildList());
    group.Add(BuildShow());
    group.Add(BuildAdd());
    group.Add(BuildEdit());
    group.Add(BuildRemove());
    group.Add(BuildRevert());
    group.Add(BuildJoin());
    group.Add(BuildLeave());
    return group;
  }

  private Command BuildList()
  {
    CliCommand command = new CliCommand(
      CommandNames.List,
      CliText.PackageGroupsListCommand,
      CliText.PackageGroupsListResult,
      ResultFields.PackageGroups,
      CommandFailures.Read);

    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      return runner.Read(call, openSystem =>
      {
        List<PackageGroupOutput> groups = openSystem.Current.PackageGroups.Select(OutputMapper.PackageGroupOf).ToList();
        return new PackageGroupListOutput(groups);
      });
    });

    return command;
  }

  private Command BuildShow()
  {
    Argument<string> idArgument = ItemOptions.IdArgument();

    CliCommand command = new CliCommand(
      CommandNames.Show,
      CliText.PackageGroupsShowCommand,
      CliText.PackageGroupsResult,
      ResultFields.PackageGroup,
      CommandFailures.ReadOne);

    command.Add(idArgument);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string idText = parseResult.GetRequiredValue(idArgument);
      return runner.Read(call, openSystem => Answer(openSystem, idText));
    });

    return command;
  }

  private Command BuildAdd()
  {
    Argument<string> idArgument = ItemOptions.IdArgument();
    Option<string?> nameOption = ItemOptions.Name(true);
    Option<string?> descriptionOption = ItemOptions.Description();
    Option<string[]> packageOption = PackageOption(true);

    CliCommand command = new CliCommand(
      CommandNames.Add,
      CliText.PackageGroupsAddCommand,
      CliText.PackageGroupsResult,
      ResultFields.PackageGroup,
      CommandFailures.Change);

    command.Add(idArgument);
    command.Add(nameOption);
    command.Add(descriptionOption);
    command.Add(packageOption);
    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string idText = parseResult.GetRequiredValue(idArgument);
      string name = parseResult.GetRequiredValue(nameOption)!;
      string? description = OptionalText.Of(parseResult.GetValue(descriptionOption));
      string[] packageNames = parseResult.GetValue(packageOption) ?? Array.Empty<string>();

      return runner.Change(
        call,
        openSystem => openSystem.AddPackageGroup(ItemId.Parse(idText), name, description, packageNames, null),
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
      CliText.PackageGroupsEditCommand,
      CliText.PackageGroupsResult,
      ResultFields.PackageGroup,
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
          PackageGroupDto current = Find(openSystem, currentId);
          string? description = OptionalText.Edited(descriptionText, current.Description);
          openSystem.EditPackageGroup(currentId, ItemId.Parse(finalIdText), name ?? current.Name, description);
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
      CliText.PackageGroupsRemoveCommand,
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
        openSystem => openSystem.RemovePackageGroup(ItemId.Parse(idText)),
        openSystem => new EmptyOutput());
    });

    return command;
  }

  // With --package, only that package's place in the group; without, the group and its packages.
  private Command BuildRevert()
  {
    Argument<string> idArgument = ItemOptions.IdArgument();
    Option<string?> packageOption = new Option<string?>(OptionNames.Package)
    {
      Description = CliText.PackageGroupsRevertPackageOption,
    };

    CliCommand command = new RevertVerb(options, runner).Build(
      CliText.PackageGroupsRevertCommand,
      (parseResult, openSystem) =>
      {
        string? packageName = parseResult.GetValue(packageOption);
        if (packageName is not null)
        {
          return PlanItemRef.ForPackageMembership(packageName);
        }

        return PlanItemRef.ForPackageGroup(ItemId.Parse(parseResult.GetRequiredValue(idArgument)));
      },
      idArgument);
    command.Add(packageOption);
    return command;
  }

  private Command BuildJoin()
  {
    Argument<string> idArgument = ItemOptions.IdArgument();
    Argument<string[]> namesArgument = PackageNamesArgument();

    CliCommand command = new CliCommand(
      CommandNames.Join,
      CliText.PackageGroupsJoinCommand,
      CliText.PackageGroupsJoinedResult,
      ResultFields.JoinedPackageGroup,
      CommandFailures.Change);

    command.Add(idArgument);
    command.Add(namesArgument);
    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string idText = parseResult.GetRequiredValue(idArgument);
      string[] packageNames = parseResult.GetRequiredValue(namesArgument);

      IReadOnlyList<DroppedPlacementOutput> dropped = Array.Empty<DroppedPlacementOutput>();

      return runner.Change(
        call,
        openSystem =>
        {
          ItemId id = ItemId.Parse(idText);
          CodeBoxRef group = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackageGroup(id));
          dropped = MoveReports.DroppedByMove(openSystem, PackagesNamed(openSystem, packageNames), group);
          openSystem.MovePackagesToGroup(packageNames, id, null);
        },
        openSystem => new JoinedPackageGroupOutput(Answer(openSystem, idText).PackageGroup, dropped));
    });

    return command;
  }

  private Command BuildLeave()
  {
    Argument<string[]> namesArgument = PackageNamesArgument();

    CliCommand command = new CliCommand(
      CommandNames.Leave,
      CliText.PackageGroupsLeaveCommand,
      CliText.EmptyResult,
      ResultFields.Empty,
      CommandFailures.Change);

    command.Add(namesArgument);
    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string[] packageNames = parseResult.GetRequiredValue(namesArgument);

      return runner.Change(
        call,
        openSystem => openSystem.MovePackagesToGroup(packageNames, null, null),
        openSystem => new EmptyOutput());
    });

    return command;
  }

  // Every version of the packages with these names, in any case, since they all join the group.
  private static List<CodeBoxRef> PackagesNamed(IOpenSystem openSystem, string[] names)
  {
    return openSystem.Current.ExternalPackages
      .Where(package => names.Contains(package.Name, StringComparer.OrdinalIgnoreCase))
      .Select(package => CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage(package.Key)))
      .ToList();
  }

  private static Argument<string[]> PackageNamesArgument()
  {
    return new Argument<string[]>(PackageNamesArgumentName)
    {
      Description = CliText.PackageGroupsNamesArgument,
      Arity = ArgumentArity.OneOrMore,
    };
  }

  private static Option<string[]> PackageOption(bool isRequired)
  {
    return new Option<string[]>(OptionNames.Package)
    {
      Description = CliText.PackageGroupsPackageOption,
      Required = isRequired,
    };
  }

  private static SinglePackageGroupOutput Answer(IOpenSystem openSystem, string idText)
  {
    PackageGroupDto group = Find(openSystem, ItemId.Parse(idText));
    return new SinglePackageGroupOutput(OutputMapper.PackageGroupOf(group));
  }

  private static PackageGroupDto Find(IOpenSystem openSystem, ItemId id)
  {
    return openSystem.Current.PackageGroups.FirstOrDefault(candidate => candidate.Id == id)
      ?? throw new DomainRuleException(string.Format(CliText.PackageGroupsNoGroupFormat, id));
  }
}
