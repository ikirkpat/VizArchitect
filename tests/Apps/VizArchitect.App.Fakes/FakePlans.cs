using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Fakes;

/// <summary>
/// Plan refs for tests, named the way Core names a plan in a system folder's plans folder.
/// </summary>
public static class FakePlans
{
  /// <summary>
  /// The plan named after this ID in the plans folder: <c>&lt;id&gt;.vap</c>.
  /// </summary>
  public static PlanRef InPlansFolder(ItemId id)
  {
    string fileName = id.Value + PlanFileFormat.Extension;
    return PlanRef.ForPlansFolder(fileName);
  }
}
