using VizArchitect.Core.Settings;
using VizArchitect.Core.Storage;

namespace VizArchitect.Core.Editing;

/// <summary>
/// Everything outside the system that an open system reads, writes or waits on.
/// </summary>
/// <param name="Store">Reads and writes the system folder.</param>
/// <param name="CodeLocationSettings">This machine's code location settings.</param>
/// <param name="EditLockStore">Reads and writes the folder's edit lock record.</param>
/// <param name="Clock">Tells the time, for the edit lock.</param>
public sealed record OpenSystemPorts(
  ISystemFolderStore Store,
  ICodeLocationSettings CodeLocationSettings,
  IEditLockStore EditLockStore,
  IClock Clock);
