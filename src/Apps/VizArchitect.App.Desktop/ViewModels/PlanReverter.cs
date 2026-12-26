using System.Globalization;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Reverts the open plan's change to an item and everything inside it, asking first when that
/// drops more than one change. Used by the change list and the box and line menus.
/// </summary>
public static class PlanReverter
{
  /// <summary>
  /// Reverts the item's change in the background through the map's activity, after asking when
  /// more than one change goes; a refusal is shown as an error.
  /// </summary>
  public static async Task Revert(IOpenSystem openSystem, IDialogService dialogs, MapActivity activity, PlanItemRef item)
  {
    int count = ChangeCountOf(openSystem.PlanChanges, item);
    if (count > 1)
    {
      string question = string.Format(CultureInfo.CurrentCulture, DialogText.RevertChangesQuestionFormat, count);
      bool isConfirmed = await dialogs.Confirm(DialogText.RevertChangesTitle, question, DialogText.RevertChangesConfirm);
      if (!isConfirmed)
      {
        return;
      }
    }

    try
    {
      await activity.WriteInBackground(() => openSystem.RevertPlanItem(item));
    }
    catch (DomainRuleException exception)
    {
      await dialogs.ShowError(exception.Message);
    }
  }

  /// <summary>
  /// How many changes reverting the item drops: its entry in the change tree and those inside it,
  /// leaving out entries listed only because they hold changes, plus the link changes that came
  /// with a move of any of them.
  /// </summary>
  public static int ChangeCountOf(IReadOnlyList<PlanChangeDto> tree, PlanItemRef item)
  {
    PlanChangeDto? entry = Find(tree, item);
    if (entry is null)
    {
      return 0;
    }

    HashSet<PlanItemRef> reverted = Flatten(new[] { entry }).Select(change => change.Item).ToHashSet();
    int followingCount = Flatten(tree).Count(change => change.Follows is PlanItemRef follows && reverted.Contains(follows) && !reverted.Contains(change.Item));
    return CountIn(entry) + followingCount;
  }

  private static IEnumerable<PlanChangeDto> Flatten(IEnumerable<PlanChangeDto> entries)
  {
    return entries.SelectMany(entry => Flatten(entry.Children).Prepend(entry));
  }

  private static PlanChangeDto? Find(IReadOnlyList<PlanChangeDto> tree, PlanItemRef item)
  {
    foreach (PlanChangeDto entry in tree)
    {
      if (entry.Item == item)
      {
        return entry;
      }

      PlanChangeDto? inside = Find(entry.Children, item);
      if (inside is not null)
      {
        return inside;
      }
    }

    return null;
  }

  // An entry that's only "modified" and holds others is listed for what it holds, not as a change, unless
  // Core says it's one itself, such as a region with a new color.
  private static int CountIn(PlanChangeDto entry)
  {
    IReadOnlyList<PlanStatus> statuses = entry.Status.Statuses;
    bool isOnlyHolding = !entry.IsOwnChange && entry.Children.Count > 0 && statuses.All(status => status is PlanStatus.Modified or PlanStatus.Unchanged);
    bool isChange = !isOnlyHolding && statuses.Any(status => status != PlanStatus.Unchanged);
    return (isChange ? 1 : 0) + entry.Children.Sum(CountIn);
  }
}
