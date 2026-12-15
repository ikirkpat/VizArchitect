namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// How Expand Diffs From Here changes a level's hiding to bring back the hidden boxes on the call
/// stack: which leave Hide's list, which are brought back from Show Only Diffs and from Show
/// Removed, and which boxes off the call stack go into Hide's list in place of a box that left it.
/// </summary>
/// <param name="UnhiddenKeys">The keys of the boxes that leave Hide's list.</param>
/// <param name="DiffsOnlyKeys">The keys of the boxes brought back while Show Only Diffs hides them.</param>
/// <param name="RemovedKeys">The keys of the removed boxes brought back while Show Removed is off.</param>
/// <param name="NewlyHidden">The boxes off the call stack that go into Hide's list.</param>
public sealed record BroughtBackBoxes(
  IReadOnlySet<string> UnhiddenKeys,
  IReadOnlySet<string> DiffsOnlyKeys,
  IReadOnlySet<string> RemovedKeys,
  IReadOnlyList<MapBoxViewModel> NewlyHidden)
{
  /// <summary>Nothing brought back.</summary>
  public static BroughtBackBoxes None { get; } = new BroughtBackBoxes(
    new HashSet<string>(),
    new HashSet<string>(),
    new HashSet<string>(),
    Array.Empty<MapBoxViewModel>());

  /// <summary>Whether it changes nothing.</summary>
  public bool IsEmpty => UnhiddenKeys.Count == 0 && DiffsOnlyKeys.Count == 0 && RemovedKeys.Count == 0 && NewlyHidden.Count == 0;
}
