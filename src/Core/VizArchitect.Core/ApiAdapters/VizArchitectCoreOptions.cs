namespace VizArchitect.Core.ApiAdapters;

/// <summary>
/// What <see cref="ServiceCollectionExtensions.AddVizArchitectCore"/> needs from the front end.
/// </summary>
public sealed class VizArchitectCoreOptions
{
  /// <summary>
  /// The full path of this machine's code location settings file. Required.
  /// </summary>
  public string CodeLocationSettingsFilePath { get; set; } = string.Empty;
}
