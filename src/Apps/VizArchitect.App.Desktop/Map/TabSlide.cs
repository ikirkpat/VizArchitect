namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Where each tab on a bar is drawn while tabs slide aside for one being dragged: each eases a step
/// at a time toward its new spot, rather than jumping there.
/// </summary>
/// <typeparam name="TTab">What a tab is.</typeparam>
public sealed class TabSlide<TTab>
  where TTab : notnull
{
  /// <summary>The share of the way left that a tab moves on each step.</summary>
  public const double StepShare = 0.35;

  /// <summary>How close to its spot a tab is when it stops easing and lands on it.</summary>
  public const double LandingDistance = 0.5;

  private readonly Dictionary<TTab, double> shownLefts = new Dictionary<TTab, double>();

  /// <summary>
  /// Where a tab's left edge is drawn now; a tab not seen before is drawn at its spot.
  /// </summary>
  public double LeftOf(TTab tab, double spot)
  {
    if (shownLefts.TryGetValue(tab, out double left))
    {
      return left;
    }

    return spot;
  }

  /// <summary>
  /// Moves each tab a step toward its spot, and forgets tabs no longer on the bar. Returns whether
  /// any tab is still on its way.
  /// </summary>
  /// <param name="spots">Each tab's left edge once it lands.</param>
  public bool Advance(IReadOnlyDictionary<TTab, double> spots)
  {
    bool isMoving = false;
    foreach (TTab gone in shownLefts.Keys.Where(tab => !spots.ContainsKey(tab)).ToList())
    {
      shownLefts.Remove(gone);
    }

    foreach (KeyValuePair<TTab, double> spot in spots)
    {
      double left = LeftOf(spot.Key, spot.Value);
      double next = left + ((spot.Value - left) * StepShare);
      if (Math.Abs(spot.Value - next) < LandingDistance)
      {
        next = spot.Value;
      }
      else
      {
        isMoving = true;
      }

      shownLefts[spot.Key] = next;
    }

    return isMoving;
  }

  /// <summary>
  /// Starts each tab from where it's drawn now, forgetting any other.
  /// </summary>
  public void Seed(IReadOnlyDictionary<TTab, double> drawnLefts)
  {
    shownLefts.Clear();
    foreach (KeyValuePair<TTab, double> drawn in drawnLefts)
    {
      shownLefts[drawn.Key] = drawn.Value;
    }
  }
}
