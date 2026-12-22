namespace VizArchitect.Core.Storage;

/// <summary>
/// Where one system is kept on disk: its system folder, and the folder its code artifacts are in
/// (code, method flows, external packages, package groups and the last refreshed time). For This
/// system's files, both are the system folder.
/// </summary>
public sealed record SystemPlaces
{
  private SystemPlaces(string systemFolder, string artifactsFolder, bool isShared)
  {
    SystemFolder = systemFolder;
    ArtifactsFolder = artifactsFolder;
    IsShared = isShared;
  }

  /// <summary>
  /// A system whose code artifacts are in its system folder (This system's files).
  /// </summary>
  public static SystemPlaces Shared(string systemFolder) => new SystemPlaces(systemFolder, systemFolder, true);

  /// <summary>
  /// A system whose code artifacts are in a folder of their own on this machine (This machine
  /// only).
  /// </summary>
  public static SystemPlaces Apart(string systemFolder, string artifactsFolder) => new SystemPlaces(systemFolder, artifactsFolder, false);

  /// <summary>
  /// The system folder: the system file, components, build units, external systems and plans.
  /// </summary>
  public string SystemFolder { get; }

  /// <summary>
  /// The folder holding the code artifacts: the system folder when <see cref="IsShared"/>.
  /// </summary>
  public string ArtifactsFolder { get; }

  /// <summary>
  /// Whether the code artifacts are in the system folder, shared with everyone who gets it.
  /// </summary>
  public bool IsShared { get; }
}
