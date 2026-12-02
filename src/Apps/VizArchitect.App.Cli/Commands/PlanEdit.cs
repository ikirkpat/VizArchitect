using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// What <c>system edit</c>'s plan options ask for: start a plan, change the plan given with
/// <c>--plan</c>, delete it, or nothing. Options left out keep what the plan has.
/// </summary>
/// <param name="StartPlanId">The ID to start a plan with, or null.</param>
/// <param name="NewId">A new ID for the plan, or null.</param>
/// <param name="Title">The plan's title, or null.</param>
/// <param name="Description">The plan's description, or null; blank clears it.</param>
/// <param name="Links">The plan's links; none keeps the plan's.</param>
/// <param name="IsDelete">Whether to delete the plan.</param>
public sealed record PlanEdit(
  string? StartPlanId,
  string? NewId,
  string? Title,
  string? Description,
  IReadOnlyList<string> Links,
  bool IsDelete)
{
  /// <summary>Whether any plan option was given.</summary>
  public bool IsAny => StartPlanId is not null || IsDelete || ChangesDetails;

  private bool ChangesDetails => NewId is not null || Title is not null || Description is not null || Links.Count > 0;

  /// <summary>
  /// Does what the options ask for.
  /// </summary>
  /// <param name="openSystem">The open system.</param>
  /// <param name="planId">The plan given with <c>--plan</c>, or null.</param>
  /// <exception cref="FormatException">The options don't go together.</exception>
  /// <exception cref="DomainRuleException">Core refused the change, or there's no such plan.</exception>
  public void ApplyTo(IOpenSystem openSystem, string? planId)
  {
    RequireOptionsGoTogether(planId);
    if (StartPlanId is not null)
    {
      Start(openSystem);
      return;
    }

    if (planId is null)
    {
      return;
    }

    ItemId id = ItemId.Parse(planId);
    if (IsDelete)
    {
      openSystem.DeletePlan(id);
      return;
    }

    Edit(openSystem, id);
  }

  private void RequireOptionsGoTogether(string? planId)
  {
    if (StartPlanId is not null && planId is not null)
    {
      throw new FormatException(CliText.StartPlanWithPlanReason);
    }

    if (IsDelete && (StartPlanId is not null || ChangesDetails))
    {
      throw new FormatException(CliText.DeletePlanWithOthersReason);
    }

    bool changesAPlan = IsDelete || ChangesDetails;
    if (changesAPlan && StartPlanId is null && planId is null)
    {
      throw new FormatException(CliText.PlanOptionsNeedAPlanReason);
    }
  }

  private void Start(IOpenSystem openSystem)
  {
    ItemId id = ItemId.Parse(StartPlanId!);
    string? description = OptionalText.Of(Description);
    openSystem.StartPlan(id, Title ?? string.Empty, description, Links);
  }

  private void Edit(IOpenSystem openSystem, ItemId currentId)
  {
    PlanDto current = openSystem.Plans.FirstOrDefault(plan => plan.Id == currentId)
      ?? throw new DomainRuleException(string.Format(CliText.NoPlanFormat, currentId));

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

    openSystem.EditPlan(currentId, id, Title ?? current.Title, description, links);
  }
}
