namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Which boxes Hide Everything Else hides: every box but the selected ones, the boxes around them
/// and the boxes inside them.
/// </summary>
public static class EverythingElse
{
  /// <summary>
  /// The boxes to hide, outermost first: each box that isn't kept, without the boxes inside it,
  /// which go with it. A box is kept when it's selected, holds a selected box, or is inside one.
  /// </summary>
  /// <param name="boxes">The level's top boxes.</param>
  /// <param name="selectedKeys">The keys of the selected boxes to keep.</param>
  public static IReadOnlyList<MapBoxViewModel> BoxesToHide(
    IReadOnlyList<MapBoxViewModel> boxes,
    IReadOnlySet<string> selectedKeys)
  {
    List<MapBoxViewModel> toHide = new List<MapBoxViewModel>();
    Queue<MapBoxViewModel> waiting = new Queue<MapBoxViewModel>(boxes);
    while (waiting.Count > 0)
    {
      MapBoxViewModel box = waiting.Dequeue();
      if (selectedKeys.Contains(box.Key))
      {
        continue;
      }

      if (!HoldsAny(box, selectedKeys))
      {
        toHide.Add(box);
        continue;
      }

      foreach (MapBoxViewModel child in box.Children)
      {
        waiting.Enqueue(child);
      }
    }

    return toHide;
  }

  // Whether a selected box is somewhere inside the box.
  private static bool HoldsAny(MapBoxViewModel box, IReadOnlySet<string> selectedKeys)
  {
    return box.WithDescendants().Skip(1).Any(inside => selectedKeys.Contains(inside.Key));
  }
}
