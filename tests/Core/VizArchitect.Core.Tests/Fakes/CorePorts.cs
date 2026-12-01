using VizArchitect.Core.Editing;
using VizArchitect.Core.Settings;
using VizArchitect.Core.Storage;

namespace VizArchitect.Core.Tests.Fakes;

/// <summary>
/// Builds the ports an open system uses out of fakes, so a test passes only the ones it looks at.
/// </summary>
public static class CorePorts
{
  /// <summary>
  /// Ports over these fakes; any left out are new, empty fakes, and the clock shows 10:00.
  /// </summary>
  public static OpenSystemPorts With(
    ISystemFolderStore store,
    ICodeLocationSettings settings,
    IEditLockStore? editLockStore = null,
    IClock? clock = null)
  {
    IEditLockStore lockStore = editLockStore ?? new FakeEditLockStore();
    IClock usedClock = clock ?? FakeClock.AtTen();
    return new OpenSystemPorts(store, settings, lockStore, usedClock);
  }
}
