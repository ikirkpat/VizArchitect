using VizArchitect.Core.Editing;

namespace VizArchitect.Core.ApiAdapters;

/// <summary>
/// What <see cref="ServiceCollectionExtensions.AddVizArchitectCore"/> needs from the front end.
/// </summary>
public sealed class VizArchitectCoreOptions
{
  private const string AppDataFolderName = "VizArchitect";
  private const string CodeLocationSettingsFileName = "code-locations.json";

  /// <summary>
  /// The full path of this machine's code location settings file. Required.
  /// </summary>
  public string CodeLocationSettingsFilePath { get; set; } = string.Empty;

  /// <summary>
  /// Which app Core runs in, so the edit lock can name it. The desktop app unless set.
  /// </summary>
  public FrontEnd FrontEnd { get; set; } = FrontEnd.Desktop;

  /// <summary>
  /// The settings file every front end on this machine uses, so they share one code location:
  /// <c>&lt;app-data&gt;/VizArchitect/code-locations.json</c>.
  /// </summary>
  public static string DefaultCodeLocationSettingsFilePath()
  {
    string appDataFolder = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    return Path.Combine(appDataFolder, AppDataFolderName, CodeLocationSettingsFileName);
  }
}
