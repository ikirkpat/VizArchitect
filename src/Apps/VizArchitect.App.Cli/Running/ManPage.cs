namespace VizArchitect.App.Cli.Running;

/// <summary>
/// The app's man page, <c>vizarchitect.1</c>, kept in the docs folder beside the app, and
/// installed into the user's own man folder so <c>man vizarchitect</c> opens it.
/// </summary>
public sealed class ManPage
{
  /// <summary>The man page's file name: section 1, user commands.</summary>
  public const string FileName = "vizarchitect.1";

  /// <summary>The environment variable that names the user's data folder.</summary>
  public const string DataHomeVariable = "XDG_DATA_HOME";

  /// <summary>The environment variable that names the user's home folder.</summary>
  public const string HomeVariable = "HOME";

  private const string ManFolderName = "man";
  private const string SectionFolderName = "man1";

  private static readonly string[] DefaultDataHomeBelowHome = { ".local", "share" };

  private readonly string docsFolder;
  private readonly Func<string, string?> environment;

  /// <summary>
  /// Creates the man page's reader and installer.
  /// </summary>
  /// <param name="docsFolder">The folder beside the app that holds the page.</param>
  /// <param name="environment">Reads an environment variable, for where to install the page.</param>
  public ManPage(string docsFolder, Func<string, string?> environment)
  {
    this.docsFolder = docsFolder;
    this.environment = environment;
  }

  /// <summary>
  /// Reads the page's roff text.
  /// </summary>
  /// <exception cref="IOException">The page is missing or can't be read.</exception>
  public string Read()
  {
    string pagePath = Path.Combine(docsFolder, FileName);
    return File.ReadAllText(pagePath);
  }

  /// <summary>
  /// Copies the page into <c>$XDG_DATA_HOME/man/man1</c>, or <c>~/.local/share/man/man1</c>
  /// without it, for the user running the app only.
  /// </summary>
  /// <exception cref="IOException">The page can't be read, or the man folder can't be written.</exception>
  public ManPageInstall Install()
  {
    string sourcePath = Path.Combine(docsFolder, FileName);
    string manPath = Path.Combine(DataHome(), ManFolderName);
    string sectionPath = Path.Combine(manPath, SectionFolderName);
    string installedTo = Path.Combine(sectionPath, FileName);

    Directory.CreateDirectory(sectionPath);
    File.Copy(sourcePath, installedTo, true);

    return new ManPageInstall(installedTo, manPath);
  }

  private string DataHome()
  {
    string? dataHome = environment(DataHomeVariable);
    if (!string.IsNullOrEmpty(dataHome))
    {
      return dataHome;
    }

    string home = environment(HomeVariable) ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    string defaultDataHomeBelowHome = Path.Combine(DefaultDataHomeBelowHome);
    return Path.Combine(home, defaultDataHomeBelowHome);
  }
}
