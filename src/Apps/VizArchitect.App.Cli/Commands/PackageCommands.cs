using System.CommandLine;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// The <c>package</c> commands: planning the external packages the system's code uses. Plan only.
/// </summary>
public sealed class PackageCommands
{
  private const string GroupName = "package";
  private const string NameArgumentName = "name";
  private const string KeyArgumentName = "key";
  private const string VersionOptionName = "--version";

  private readonly CliOptions options;
  private readonly SystemFolderRunner runner;

  /// <summary>
  /// Creates the commands' builder.
  /// </summary>
  public PackageCommands(CliOptions options, SystemFolderRunner runner)
  {
    this.options = options;
    this.runner = runner;
  }

  /// <summary>
  /// Builds the <c>package</c> group and its commands.
  /// </summary>
  public Command Build()
  {
    Command group = new Command(GroupName, CliText.PackageGroup);
    group.Add(BuildAdd());
    group.Add(BuildEdit());
    group.Add(BuildRemove());
    group.Add(BuildRevert());
    return group;
  }

  private Command BuildAdd()
  {
    Argument<string> nameArgument = new Argument<string>(NameArgumentName) { Description = CliText.PackageNameArgument };
    Option<string?> versionOption = VersionOption(true);

    CliCommand command = new CliCommand(
      CommandNames.Add,
      CliText.PackageAddCommand,
      CliText.PackageResult,
      ResultFields.Package,
      CommandFailures.Change);

    command.Add(nameArgument);
    command.Add(versionOption);
    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string name = parseResult.GetRequiredValue(nameArgument);
      string version = parseResult.GetRequiredValue(versionOption)!;

      return runner.Change(
        call,
        openSystem => openSystem.AddExternalPackage(name, version),
        openSystem => Answer(openSystem, name, version));
    });

    return command;
  }

  private Command BuildEdit()
  {
    Argument<string> keyArgument = KeyArgument();
    Option<string?> nameOption = ItemOptions.Name(false);
    Option<string?> versionOption = VersionOption(false);

    CliCommand command = new CliCommand(
      CommandNames.Edit,
      CliText.PackageEditCommand,
      CliText.PackageResult,
      ResultFields.Package,
      CommandFailures.Change);

    command.Add(keyArgument);
    command.Add(nameOption);
    command.Add(versionOption);
    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string key = parseResult.GetRequiredValue(keyArgument);
      string? nameText = parseResult.GetValue(nameOption);
      string? versionText = parseResult.GetValue(versionOption);
      string name = string.Empty;
      string version = string.Empty;

      return runner.Change(
        call,
        openSystem =>
        {
          ExternalPackageDto current = Find(openSystem, key);
          name = nameText ?? current.Name;
          version = versionText ?? current.Version;
          openSystem.EditExternalPackage(key, name, version);
        },
        openSystem => Answer(openSystem, name, version));
    });

    return command;
  }

  private Command BuildRevert()
  {
    Argument<string> keyArgument = KeyArgument();
    return new RevertVerb(options, runner).Build(
      CliText.PackageRevertCommand,
      (parseResult, openSystem) =>
      {
        CodeOwnerRef package = CodeOwnerRef.ForPackage(parseResult.GetRequiredValue(keyArgument));
        return PlanItemRef.ForBox(ItemKind.ExternalPackage, CodeBoxRef.ForOwner(package));
      },
      keyArgument);
  }

  private Command BuildRemove()
  {
    Argument<string> keyArgument = KeyArgument();

    CliCommand command = new CliCommand(
      CommandNames.Remove,
      CliText.PackageRemoveCommand,
      CliText.EmptyResult,
      ResultFields.Empty,
      CommandFailures.Change);

    command.Add(keyArgument);
    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string key = parseResult.GetRequiredValue(keyArgument);
      return runner.Change(
        call,
        openSystem => openSystem.RemoveExternalPackage(key),
        openSystem => new EmptyOutput());
    });

    return command;
  }

  private static Argument<string> KeyArgument()
  {
    return new Argument<string>(KeyArgumentName) { Description = CliText.PackageKeyArgument };
  }

  private static Option<string?> VersionOption(bool isRequired)
  {
    return new Option<string?>(VersionOptionName)
    {
      Description = CliText.PackageVersionOption,
      Required = isRequired,
    };
  }

  private static SinglePackageOutput Answer(IOpenSystem openSystem, string name, string version)
  {
    ExternalPackageDto package = openSystem.Current.ExternalPackages
      .FirstOrDefault(candidate => candidate.Name == name.Trim() && candidate.Version == version.Trim())
      ?? throw new DomainRuleException(string.Format(CliText.NoPackageFormat, name.Trim() + "@" + version.Trim()));

    return new SinglePackageOutput(OutputMapper.PackageOf(package));
  }

  private static ExternalPackageDto Find(IOpenSystem openSystem, string key)
  {
    return openSystem.Current.ExternalPackages.FirstOrDefault(package => package.Key == key)
      ?? throw new DomainRuleException(string.Format(CliText.NoPackageFormat, key));
  }
}
