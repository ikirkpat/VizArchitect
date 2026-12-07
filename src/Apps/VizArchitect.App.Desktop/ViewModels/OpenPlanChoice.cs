using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One plan in the Open Plan dialog's list: its title, and for a recent plan kept outside the
/// plans folder, where its file is.
/// </summary>
/// <param name="Plan">The plan.</param>
public sealed record OpenPlanChoice(PlanDto Plan)
{
  /// <summary>
  /// The plan's title.
  /// </summary>
  public string Title => Plan.Title;

  /// <summary>
  /// The full path of a recent plan's file, or null for a plan in the plans folder.
  /// </summary>
  public string? Path => Plan.IsRecent ? Plan.FilePath : null;
}
