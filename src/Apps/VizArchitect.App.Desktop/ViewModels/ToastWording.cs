using System.Globalization;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Words the toast that confirms a change: one sentence saying what it did, ending with the plan's
/// title when it went into a plan.
/// </summary>
public static class ToastWording
{
  /// <summary>
  /// The toast shown when another app saved the system and it was read again.
  /// </summary>
  public static string ReloadedText => ToastText.Reloaded;

  /// <summary>
  /// The sentence confirming what a change did.
  /// </summary>
  public static string TextOf(ChangeSummaryDto summary)
  {
    string subject = SubjectOf(summary);
    string text = string.Format(CultureInfo.CurrentCulture, FormatOf(summary.Action), subject, summary.TargetName);
    if (summary.PlanTitle is null || IsAboutAPlan(summary.Action))
    {
      return text;
    }

    return string.Format(CultureInfo.CurrentCulture, ToastText.InPlanFormat, text, summary.PlanTitle);
  }

  // One item by its name; several (or none) by how many.
  private static string SubjectOf(ChangeSummaryDto summary)
  {
    if (summary.Count == 1 && summary.ItemNames.Count == 1)
    {
      return summary.ItemNames[0];
    }

    return string.Format(CultureInfo.CurrentCulture, ToastText.ItemCountFormat, summary.Count);
  }

  // A change to a plan itself names the plan already.
  private static bool IsAboutAPlan(ChangeAction action)
  {
    return action is ChangeAction.PlanStarted or ChangeAction.PlanEdited or ChangeAction.PlanDeleted;
  }

  private static string FormatOf(ChangeAction action)
  {
    return action switch
    {
      ChangeAction.Added => ToastText.AddedFormat,
      ChangeAction.Edited => ToastText.EditedFormat,
      ChangeAction.Renamed => ToastText.RenamedFormat,
      ChangeAction.Removed => ToastText.RemovedFormat,
      ChangeAction.Moved => ToastText.MovedFormat,
      ChangeAction.Linked => ToastText.LinkedFormat,
      ChangeAction.Unlinked => ToastText.UnlinkedFormat,
      ChangeAction.Grouped => ToastText.GroupedFormat,
      ChangeAction.Ungrouped => ToastText.UngroupedFormat,
      ChangeAction.JoinedGroup => ToastText.JoinedGroupFormat,
      ChangeAction.LeftGroup => ToastText.LeftGroupFormat,
      ChangeAction.PlacedInRegion => ToastText.PlacedInRegionFormat,
      ChangeAction.TakenOutOfRegion => ToastText.TakenOutOfRegionFormat,
      ChangeAction.PutInMiddle => ToastText.PutInMiddleFormat,
      ChangeAction.TakenOutOfMiddle => ToastText.TakenOutOfMiddleFormat,
      ChangeAction.MadeSubRegion => ToastText.MadeSubRegionFormat,
      ChangeAction.Reordered => ToastText.ReorderedFormat,
      ChangeAction.SharedEqually => ToastText.SharedEquallyFormat,
      ChangeAction.Arranged => ToastText.ArrangedFormat,
      ChangeAction.LayoutReset => ToastText.LayoutResetFormat,
      ChangeAction.Reverted => ToastText.RevertedFormat,
      ChangeAction.Generated => ToastText.GeneratedFormat,
      ChangeAction.Refreshed => ToastText.RefreshedFormat,
      ChangeAction.PlanStarted => ToastText.PlanStartedFormat,
      ChangeAction.PlanEdited => ToastText.PlanEditedFormat,
      ChangeAction.PlanDeleted => ToastText.PlanDeletedFormat,
      ChangeAction.CodeLocationSet => ToastText.CodeLocationSetFormat,
      _ => ToastText.SavedFormat,
    };
  }
}
