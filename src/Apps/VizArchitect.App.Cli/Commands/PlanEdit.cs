using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// What the options of <c>plan start</c> or <c>plan edit</c> ask for. Options left out keep what
/// the plan has.
/// </summary>
/// <param name="NewId">A new ID for the plan, or null.</param>
/// <param name="Title">The plan's title, or null.</param>
/// <param name="Description">The plan's description, or null; blank clears it.</param>
/// <param name="Links">The plan's links; none keeps the plan's.</param>
/// <param name="Path">Where a new plan's file goes, as typed: a folder or a <c>.vap</c> file, or null.</param>
public sealed record PlanEdit(
  string? NewId,
  string? Title,
  string? Description,
  IReadOnlyList<string> Links,
  string? Path)
{
  private bool ChangesDetails => NewId is not null || Title is not null || Description is not null || Links.Count > 0;

  /// <summary>
  /// Starts a plan and opens it.
  /// </summary>
  /// <param name="openSystem">The open system.</param>
  /// <param name="id">The new plan's ID.</param>
  /// <param name="filePath">The full path of its file, or null for the plans folder.</param>
  /// <exception cref="DomainRuleException">Core refused the plan.</exception>
  public void Start(IOpenSystem openSystem, ItemId id, string? filePath)
  {
    string? description = OptionalText.Of(Description);
    openSystem.StartPlan(id, Title ?? string.Empty, description, Links, filePath);
  }

  /// <summary>
  /// Changes the open plan.
  /// </summary>
  /// <exception cref="FormatException">No option was given.</exception>
  /// <exception cref="DomainRuleException">Core refused the change.</exception>
  public void Edit(IOpenSystem openSystem)
  {
    if (!ChangesDetails)
    {
      throw new FormatException(CliText.PlanEditNeedsAnOptionReason);
    }

    PlanDto current = openSystem.Plans.First(plan => plan.Ref == openSystem.OpenPlanRef);
    ItemId id = current.Id;
    if (NewId is not null)
    {
      id = ItemId.Parse(NewId);
    }

    string? description = OptionalText.Edited(Description, current.Description);
    IReadOnlyList<string> links = current.Links;
    if (Links.Count > 0)
    {
      links = Links;
    }

    openSystem.EditPlan(current.Ref, id, Title ?? current.Title, description, links);
  }
}
