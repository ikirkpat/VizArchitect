namespace VizArchitect.Core.Api;

/// <summary>
/// With a plan open, whether Show Only Diffs hides a box, for each way Primarily Nodes and Show
/// Removed can be set. With no plan open, every answer is false.
/// </summary>
/// <param name="Outside">Whether Show Only Diffs hides it.</param>
/// <param name="OutsidePrimary">Whether it hides it with Primarily Nodes on.</param>
/// <param name="OutsideLessRemoved">
/// Whether it hides it with Show Removed off: a removed box isn't a diff, and a line wholly removed
/// or touching a removed box isn't a changed line.
/// </param>
/// <param name="OutsidePrimaryLessRemoved">Whether it hides it with Primarily Nodes on and Show Removed off.</param>
public readonly record struct DiffMarksDto(
  bool Outside,
  bool OutsidePrimary,
  bool OutsideLessRemoved,
  bool OutsidePrimaryLessRemoved)
{
  /// <summary>Whether Show Only Diffs hides the box with these settings.</summary>
  /// <param name="primarilyNodes">Whether Primarily Nodes is on.</param>
  /// <param name="showRemoved">Whether Show Removed is on.</param>
  public bool IsOutside(bool primarilyNodes, bool showRemoved)
  {
    if (showRemoved && primarilyNodes)
    {
      return OutsidePrimary;
    }

    if (showRemoved)
    {
      return Outside;
    }

    if (primarilyNodes)
    {
      return OutsidePrimaryLessRemoved;
    }

    return OutsideLessRemoved;
  }
}
