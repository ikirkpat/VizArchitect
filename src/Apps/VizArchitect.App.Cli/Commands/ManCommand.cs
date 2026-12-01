using System.CommandLine;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// <c>man</c>: prints the app's man page as it is, or, with <c>--json</c>, inside the usual answer;
/// with <c>--install</c>, copies it into the user's own man folder.
/// </summary>
public sealed class ManCommand
{
  private const string Name = "man";
  private const string JsonName = "--json";
  private const string InstallName = "--install";

  private readonly CliOptions options;
  private readonly SystemFolderRunner runner;
  private readonly ManPage manPage;

  /// <summary>
  /// Creates the command's builder.
  /// </summary>
  public ManCommand(CliOptions options, SystemFolderRunner runner, ManPage manPage)
  {
    this.options = options;
    this.runner = runner;
    this.manPage = manPage;
  }

  /// <summary>
  /// Builds <c>man</c>.
  /// </summary>
  public Command Build()
  {
    Option<bool> json = new Option<bool>(JsonName)
    {
      Description = CliText.ManJsonOption,
    };

    Option<bool> install = new Option<bool>(InstallName)
    {
      Description = CliText.ManInstallOption,
    };

    CliCommand command = new CliCommand(

      Name,

      CliText.ManCommand,

      CliText.ManResult,

      ResultFields.Man,

      CommandFailures.NoFolder);

    command.Add(json);
    command.Add(install);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      bool isJson = parseResult.GetValue(json);
      bool isInstall = parseResult.GetValue(install);

      if (isInstall)
      {
        return runner.Run(call, () =>
        {
          ManPageInstall installed = manPage.Install();
          object result = new ManPageInstallOutput(installed.InstalledTo, installed.ManPath);
          return Task.FromResult(result);
        });
      }

      if (isJson)
      {
        return runner.Run(call, () =>
        {
          string page = manPage.Read();
          object result = new ManPageOutput(page);
          return Task.FromResult(result);
        });
      }

      return runner.RunPage(call, manPage.Read);
    });

    return command;
  }
}
