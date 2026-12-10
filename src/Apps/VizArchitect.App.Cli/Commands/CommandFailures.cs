using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Text;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// The failures commands can give, grouped by what a command does: most commands use one of these
/// lists as they are.
/// </summary>
public static class CommandFailures
{
  private static readonly CommandFailure Usage = new CommandFailure(ErrorKinds.Usage, CliText.UsageFailureWhen);
  private static readonly CommandFailure Folder = new CommandFailure(ErrorKinds.Folder, CliText.FolderFailureWhen);
  private static readonly CommandFailure Disk = new CommandFailure(ErrorKinds.Disk, CliText.DiskFailureWhen);
  private static readonly CommandFailure Rule = new CommandFailure(ErrorKinds.Rule, CliText.RuleFailureWhen);
  private static readonly CommandFailure Locked = new CommandFailure(ErrorKinds.Locked, CliText.LockedFailureWhen);
  private static readonly CommandFailure NoSuchItem = new CommandFailure(ErrorKinds.Rule, CliText.NoSuchItemFailureWhen);
  private static readonly CommandFailure CreateRule = new CommandFailure(ErrorKinds.Rule, CliText.CreateRuleFailureWhen);
  private static readonly CommandFailure NotesRule = new CommandFailure(ErrorKinds.Rule, CliText.NotesRuleFailureWhen);

  /// <summary>A command that needs no system folder, such as <c>describe</c> or <c>man</c>.</summary>
  public static readonly IReadOnlyList<CommandFailure> NoFolder = new[] { Usage, Disk };

  /// <summary>A command that only reads the system, or changes only this machine's settings.</summary>
  public static readonly IReadOnlyList<CommandFailure> Read = new[] { Usage, Folder, Disk };

  /// <summary>A command that only reads the system, but that Core can refuse, such as for a member with no flow.</summary>
  public static readonly IReadOnlyList<CommandFailure> ReadRefusable = new[] { Usage, Folder, Disk, Rule };

  /// <summary>A command that reads one item by its ID, which fails when there's no such item.</summary>
  public static readonly IReadOnlyList<CommandFailure> ReadOne = new[] { Usage, Folder, Disk, NoSuchItem };

  /// <summary>A command that changes the system and saves it, under the edit lock.</summary>
  public static readonly IReadOnlyList<CommandFailure> Change = new[] { Usage, Folder, Disk, Rule, Locked };

  /// <summary><c>system create</c>: makes a new system folder, so it needs no system folder and takes no lock.</summary>
  public static readonly IReadOnlyList<CommandFailure> Create = new[] { Usage, Disk, CreateRule };

  /// <summary><c>lock</c>: takes the edit lock, so it fails while another app holds it.</summary>
  public static readonly IReadOnlyList<CommandFailure> Lock = new[] { Usage, Folder, Disk, Locked };

  /// <summary>A <c>comment</c> command: works under a plan, and never takes the edit lock.</summary>
  public static readonly IReadOnlyList<CommandFailure> Notes = new[] { Usage, Folder, Disk, NotesRule };
}
