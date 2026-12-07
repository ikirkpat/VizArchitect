using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Which entries of the change list are open. An entry starts open, except a type, and a file
/// with no type changed inside it, so the list shows down to the types and files. What the user
/// opens or closes is kept across reloads while the same plan stays open. Screen state, never saved.
/// </summary>
public sealed class PlanChangeExpansion
{
  private readonly Dictionary<PlanItemRef, bool> setByHand = new Dictionary<PlanItemRef, bool>();

  /// <summary>
  /// Whether the entry shows the entries inside it.
  /// </summary>
  /// <param name="change">The entry.</param>
  public bool IsExpanded(PlanChangeDto change)
  {
    if (setByHand.TryGetValue(change.Item, out bool isExpanded))
    {
      return isExpanded;
    }

    return StartsExpanded(change);
  }

  /// <summary>
  /// Keeps the entry open or closed, as the user left it.
  /// </summary>
  /// <param name="item">The entry's item.</param>
  /// <param name="isExpanded">Whether it is open.</param>
  public void Note(PlanItemRef item, bool isExpanded)
  {
    setByHand[item] = isExpanded;
  }

  /// <summary>
  /// Drops what the user opened or closed, so every entry starts as it would in a new list.
  /// </summary>
  public void Forget()
  {
    setByHand.Clear();
  }

  private static bool StartsExpanded(PlanChangeDto change)
  {
    if (IsType(change))
    {
      return false;
    }

    if (change.Item.Kind == ItemKind.CodeFile && change.Item.Link is null)
    {
      return HoldsAType(change);
    }

    return true;
  }

  private static bool HoldsAType(PlanChangeDto change)
  {
    return change.Children.Any(child => IsType(child) || HoldsAType(child));
  }

  // A link's kind is its source's, so a link from a type isn't a type.
  private static bool IsType(PlanChangeDto change)
  {
    return change.Item.Kind == ItemKind.Type && change.Item.Link is null;
  }
}
