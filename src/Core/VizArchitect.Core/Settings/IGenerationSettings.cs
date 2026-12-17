namespace VizArchitect.Core.Settings;

/// <summary>
/// This machine's settings for generating code, kept outside every system folder.
/// </summary>
public interface IGenerationSettings
{
  /// <summary>
  /// How many build units one run may read at the same time on this machine: always 1 or more.
  /// </summary>
  Task<int> BuildUnitsAtOnce();
}
