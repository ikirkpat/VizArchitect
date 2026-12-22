using VizArchitect.Core.Api;
using VizArchitect.Core.Editing;

namespace VizArchitect.Core.ApiAdapters;

/// <summary>
/// What <see cref="ServiceCollectionExtensions.AddVizArchitectCore"/> needs from the front end.
/// </summary>
public sealed class VizArchitectCoreOptions
{
  private const string AppDataFolderName = "VizArchitect";
  private const string CodeLocationSettingsFileName = "code-locations.json";
  private const string CodeEditorSettingsFileName = "code-editor.json";
  private const string RecentPlansFileName = "recent-plans.json";
  private const string GenerationSettingsFileName = "generation.json";
  private const string CodeArtifactsFoldersFileName = "code-artifacts-folders.json";
  private const string CodeArtifactsFolderName = "code-artifacts";

  /// <summary>
  /// The full path of this machine's code location settings file. Required.
  /// </summary>
  public string CodeLocationSettingsFilePath { get; set; } = string.Empty;

  /// <summary>
  /// The full path of this machine's code editor settings file. When it isn't set, it's
  /// <c>code-editor.json</c> in the same folder as the code location settings file.
  /// </summary>
  public string CodeEditorSettingsFilePath { get; set; } = string.Empty;

  /// <summary>
  /// The full path of this machine's recent plans file. When it isn't set, it's
  /// <c>recent-plans.json</c> in the same folder as the code location settings file.
  /// </summary>
  public string RecentPlansFilePath { get; set; } = string.Empty;

  /// <summary>
  /// The full path of this machine's generation settings file. When it isn't set, it's
  /// <c>generation.json</c> in the same folder as the code location settings file.
  /// </summary>
  public string GenerationSettingsFilePath { get; set; } = string.Empty;

  /// <summary>
  /// The folder each This machine only system's default code artifacts folder is made in. When it
  /// isn't set, it's <see cref="DefaultCodeArtifactsRoot"/>.
  /// </summary>
  public string CodeArtifactsRoot { get; set; } = string.Empty;

  /// <summary>
  /// Which app Core runs in, so the edit lock can name it. The desktop app unless set.
  /// </summary>
  public FrontEnd FrontEnd { get; set; } = FrontEnd.Desktop;

  /// <summary>
  /// Finds who writes this app's notes. Required: it's the one port the app supplies itself, since
  /// each app finds its author its own way.
  /// </summary>
  public INoteAuthorFinder? NoteAuthorFinder { get; set; }

  /// <summary>
  /// The settings file every front end on this machine uses, so they share one code location:
  /// <c>&lt;app-data&gt;/VizArchitect/code-locations.json</c>.
  /// </summary>
  public static string DefaultCodeLocationSettingsFilePath()
  {
    // Not checked to exist: on a new Linux user's machine it may not yet, and is made on the first write.
    string appDataFolder = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify);
    return Path.Combine(appDataFolder, AppDataFolderName, CodeLocationSettingsFileName);
  }

  /// <summary>
  /// The code editor settings file every front end on this machine uses:
  /// <c>&lt;app-data&gt;/VizArchitect/code-editor.json</c>, next to the code location settings.
  /// </summary>
  public static string DefaultCodeEditorSettingsFilePath()
  {
    string codeLocationSettingsFilePath = DefaultCodeLocationSettingsFilePath();
    return CodeEditorSettingsFilePathBeside(codeLocationSettingsFilePath);
  }

  /// <summary>
  /// The code editor settings file to use: the one set, or <c>code-editor.json</c> beside the code
  /// location settings file.
  /// </summary>
  public string CodeEditorSettingsFilePathInUse()
  {
    if (!string.IsNullOrEmpty(CodeEditorSettingsFilePath))
    {
      return CodeEditorSettingsFilePath;
    }

    return CodeEditorSettingsFilePathBeside(CodeLocationSettingsFilePath);
  }

  /// <summary>
  /// The recent plans file to use: the one set, or <c>recent-plans.json</c> beside the code
  /// location settings file.
  /// </summary>
  public string RecentPlansFilePathInUse()
  {
    if (!string.IsNullOrEmpty(RecentPlansFilePath))
    {
      return RecentPlansFilePath;
    }

    return FileBeside(CodeLocationSettingsFilePath, RecentPlansFileName);
  }

  /// <summary>
  /// The folder every front end on this machine makes default code artifacts folders in:
  /// <c>&lt;local-app-data&gt;/VizArchitect/code-artifacts</c>, the place each operating system gives
  /// one user's own data on one machine (<c>%LOCALAPPDATA%</c> on Windows,
  /// <c>~/Library/Application Support</c> on macOS, <c>~/.local/share</c> on Linux), never a cache.
  /// </summary>
  public static string DefaultCodeArtifactsRoot()
  {
    // Not checked to exist: on a new Linux user's machine it may not yet, and is made on the first write.
    string localAppDataFolder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify);
    return Path.Combine(localAppDataFolder, AppDataFolderName, CodeArtifactsFolderName);
  }

  /// <summary>
  /// The folder default code artifacts folders are made in: the one set, or
  /// <see cref="DefaultCodeArtifactsRoot"/>.
  /// </summary>
  public string CodeArtifactsRootInUse()
  {
    if (!string.IsNullOrEmpty(CodeArtifactsRoot))
    {
      return CodeArtifactsRoot;
    }

    return DefaultCodeArtifactsRoot();
  }

  /// <summary>
  /// This machine's list of code artifacts folders: <c>code-artifacts-folders.json</c> beside the
  /// code location settings file.
  /// </summary>
  public string CodeArtifactsFoldersFilePathInUse()
  {
    return FileBeside(CodeLocationSettingsFilePath, CodeArtifactsFoldersFileName);
  }

  /// <summary>
  /// The generation settings file to use: the one set, or <c>generation.json</c> beside the code
  /// location settings file.
  /// </summary>
  public string GenerationSettingsFilePathInUse()
  {
    if (!string.IsNullOrEmpty(GenerationSettingsFilePath))
    {
      return GenerationSettingsFilePath;
    }

    return FileBeside(CodeLocationSettingsFilePath, GenerationSettingsFileName);
  }

  private static string CodeEditorSettingsFilePathBeside(string codeLocationSettingsFilePath)
  {
    return FileBeside(codeLocationSettingsFilePath, CodeEditorSettingsFileName);
  }

  private static string FileBeside(string codeLocationSettingsFilePath, string fileName)
  {
    string folder = Path.GetDirectoryName(codeLocationSettingsFilePath) ?? string.Empty;
    return Path.Combine(folder, fileName);
  }
}
