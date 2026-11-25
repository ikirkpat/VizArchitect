using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Settings;

/// <summary>
/// This machine's own code location settings, kept outside every system folder and found by the
/// system folder's path on this machine.
/// </summary>
public interface ICodeLocationSettings
{
  /// <summary>
  /// What this machine remembers for the system in this folder, or null if nothing.
  /// </summary>
  Task<MachineCodeLocation?> Get(string systemFolderPath);

  /// <summary>
  /// Remembers the code location's full path for the system in this folder.
  /// </summary>
  Task SetPath(string systemFolderPath, string absolutePath);

  /// <summary>
  /// Remembers which code location to use for the system in this folder.
  /// </summary>
  Task SetPickedSource(string systemFolderPath, CodeLocationSource source);
}
