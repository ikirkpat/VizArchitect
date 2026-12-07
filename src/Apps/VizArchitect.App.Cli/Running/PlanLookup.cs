using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Running;

/// <summary>
/// Finds a plan of the open system that a command names by ID.
/// </summary>
public static class PlanLookup
{
  /// <summary>
  /// The plan with this ID in the system folder's plans folder. IDs are unique only there, so a
  /// plan kept anywhere else isn't found by ID.
  /// </summary>
  /// <exception cref="DomainRuleException">The plans folder has no plan with that ID.</exception>
  public static PlanDto InPlansFolder(IOpenSystem openSystem, ItemId id)
  {
    PlanDto? plan = openSystem.Plans.FirstOrDefault(candidate => candidate.Id == id && candidate.Ref.PlansFolderFileName is not null);
    if (plan is null)
    {
      throw new DomainRuleException(string.Format(CliText.NoPlanFormat, id));
    }

    return plan;
  }
}
