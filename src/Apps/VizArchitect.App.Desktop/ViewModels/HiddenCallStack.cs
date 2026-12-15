using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Which hidden boxes Expand Diffs From Here brings back: the boxes on the call stack Core names.
/// A box on it leaves Hide's list, and each box inside it that isn't on the call stack goes into
/// Hide's list in its place, so its siblings stay hidden. A box Show Only Diffs or Show Removed
/// hides is brought back from it, unless only Primarily Nodes hides it. Boxes the View toggles
/// leave off aren't on the map, so they're never met.
/// </summary>
public static class HiddenCallStack
{
  /// <summary>
  /// How the level's hiding changes to bring back the hidden boxes on the call stack.
  /// </summary>
  /// <param name="boxes">The level's top boxes, as Core gave them with the opened boxes open, before any hiding.</param>
  /// <param name="callStack">The boxes Core names on the call stack.</param>
  /// <param name="refOf">A box's ref, as Core names it, or null.</param>
  /// <param name="hiding">The level's hiding rule now.</param>
  public static BroughtBackBoxes BroughtBack(
    IReadOnlyList<MapBoxViewModel> boxes,
    IReadOnlyCollection<CodeBoxRef> callStack,
    Func<MapBoxViewModel, CodeBoxRef?> refOf,
    LevelHiding hiding)
  {
    if (callStack.Count == 0)
    {
      return BroughtBackBoxes.None;
    }

    HashSet<CodeBoxRef> callStackSet = callStack.ToHashSet();
    Walk walk = new Walk(callStackSet, refOf, hiding);
    walk.Visit(boxes, false);
    return walk.Result();
  }

  // One walk down the call stack, gathering what changes.
  private sealed class Walk
  {
    private readonly IReadOnlySet<CodeBoxRef> callStack;
    private readonly Func<MapBoxViewModel, CodeBoxRef?> refOf;
    private readonly LevelHiding hiding;
    private readonly HashSet<string> unhiddenKeys = new HashSet<string>();
    private readonly HashSet<string> diffsOnlyKeys = new HashSet<string>();
    private readonly HashSet<string> removedKeys = new HashSet<string>();
    private readonly List<MapBoxViewModel> newlyHidden = new List<MapBoxViewModel>();

    public Walk(IReadOnlySet<CodeBoxRef> callStack, Func<MapBoxViewModel, CodeBoxRef?> refOf, LevelHiding hiding)
    {
      this.callStack = callStack;
      this.refOf = refOf;
      this.hiding = hiding;
    }

    // Goes into each box on the call stack; inside a box that left Hide's list, a box off the
    // call stack is hidden in its place.
    public void Visit(IEnumerable<MapBoxViewModel> boxes, bool isInsideUnhidden)
    {
      foreach (MapBoxViewModel box in boxes)
      {
        if (IsOnCallStack(box))
        {
          VisitOnCallStack(box, isInsideUnhidden);
          continue;
        }

        if (isInsideUnhidden && !hiding.IsHiddenByHide(box))
        {
          newlyHidden.Add(box);
        }
      }
    }

    public BroughtBackBoxes Result() => new BroughtBackBoxes(unhiddenKeys, diffsOnlyKeys, removedKeys, newlyHidden);

    private void VisitOnCallStack(MapBoxViewModel box, bool isInsideUnhidden)
    {
      if (IsHiddenOnlyByPrimarilyNodes(box))
      {
        return;
      }

      bool isUnhidden = hiding.IsHiddenByHide(box);
      if (isUnhidden)
      {
        unhiddenKeys.Add(box.Key);
      }

      if (hiding.IsHiddenByDiffsOnly(box))
      {
        diffsOnlyKeys.Add(box.Key);
      }

      if (hiding.IsHiddenByShowRemoved(box))
      {
        removedKeys.Add(box.Key);
      }

      bool isChildInsideUnhidden = isInsideUnhidden || isUnhidden;
      Visit(box.Children, isChildInsideUnhidden);
    }

    private bool IsOnCallStack(MapBoxViewModel box) => refOf(box) is CodeBoxRef boxRef && callStack.Contains(boxRef);

    private bool IsHiddenOnlyByPrimarilyNodes(MapBoxViewModel box) => hiding.IsHiddenByDiffsOnly(box) && !hiding.IsHiddenByDiffsOnlyItself(box);
  }
}
