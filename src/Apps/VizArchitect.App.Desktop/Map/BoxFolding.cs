using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Works out which expanded boxes fold into their only shown child, so a run of expanded boxes that
/// each show only the next is drawn as one box listing each of them on its own line. A box folds
/// when it's expanded with exactly one box shown inside it, that box is expanded with something
/// shown inside it too, neither is a package group, and no drawn line starts or ends at either.
/// </summary>
public static class BoxFolding
{
  /// <summary>
  /// The keys of every box, at any depth, that folds into its only shown child.
  /// </summary>
  /// <param name="boxes">The level's top boxes, each holding only its shown children.</param>
  /// <param name="lineEndKeys">The keys of the boxes a drawn line starts or ends at.</param>
  public static IReadOnlySet<string> FoldedKeys(IReadOnlyList<MapBoxViewModel> boxes, IReadOnlySet<string> lineEndKeys)
  {
    HashSet<string> folded = new HashSet<string>();
    foreach (MapBoxViewModel box in boxes.SelectMany(top => top.WithDescendants()))
    {
      if (FoldsIntoItsChild(box, lineEndKeys))
      {
        folded.Add(box.Key);
      }
    }

    return folded;
  }

  private static bool FoldsIntoItsChild(MapBoxViewModel box, IReadOnlySet<string> lineEndKeys)
  {
    if (!CanBeInARun(box, lineEndKeys) || box.Children.Count != 1)
    {
      return false;
    }

    return CanBeInARun(box.Children[0], lineEndKeys);
  }

  // An expanded box showing something, that isn't a package group, a region or a line's end.
  private static bool CanBeInARun(MapBoxViewModel box, IReadOnlySet<string> lineEndKeys)
  {
    if (!box.IsExpanded || box.Children.Count == 0)
    {
      return false;
    }

    return !box.IsPackageGroup && !box.IsRegion && !lineEndKeys.Contains(box.Key);
  }
}
