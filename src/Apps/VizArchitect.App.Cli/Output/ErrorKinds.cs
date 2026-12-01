namespace VizArchitect.App.Cli.Output;

/// <summary>
/// The kinds of failure an answer can report, as written in its <c>error.kind</c>.
/// </summary>
public static class ErrorKinds
{
  /// <summary>A change broke one of the product's rules; nothing was saved.</summary>
  public const string Rule = "rule";

  /// <summary>The folder isn't a system folder, or can't be read.</summary>
  public const string Folder = "folder";

  /// <summary>Another app holds the system's edit lock.</summary>
  public const string Locked = "locked";

  /// <summary>A file couldn't be read or written.</summary>
  public const string Disk = "disk";

  /// <summary>The command line itself is wrong: an unknown command, a missing argument.</summary>
  public const string Usage = "usage";
}
