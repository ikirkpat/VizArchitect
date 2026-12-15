using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// What the architect changed about how one level looks, copied to the same level of a new window:
/// the boxes hidden and shown again by hand, the code boxes expanded and collapsed, the lines
/// hidden and brought back, and on a method flow the paths collapsed and the used members opened.
/// </summary>
/// <param name="Hidden">The boxes hidden by hand.</param>
/// <param name="ShownByHand">The boxes Diffs Only would hide that were shown by hand.</param>
/// <param name="ShownRemovedByHand">The boxes Show Removed would hide that were shown by hand.</param>
/// <param name="Expanded">The code boxes showing what's inside them.</param>
/// <param name="Collapsed">The code boxes not showing what's inside them.</param>
/// <param name="AreConnectionsHidden">Whether View → Hide All Connections is on.</param>
/// <param name="ConnectionsShownTo">The boxes whose lines in were brought back.</param>
/// <param name="ConnectionsShownFrom">The boxes whose lines out were brought back.</param>
/// <param name="ConnectionsShownBetween">The lines brought back one by one, by their ends.</param>
/// <param name="FlowCollapsed">A method flow's collapsed paths; empty on other levels.</param>
/// <param name="FlowOpened">A method flow's used members opened; empty on other levels.</param>
public sealed record LevelViewState(
  IReadOnlyList<HiddenBoxViewModel> Hidden,
  IReadOnlyList<string> ShownByHand,
  IReadOnlyList<string> ShownRemovedByHand,
  IReadOnlyList<CodeBoxRef> Expanded,
  IReadOnlyList<CodeBoxRef> Collapsed,
  bool AreConnectionsHidden,
  IReadOnlyList<string> ConnectionsShownTo,
  IReadOnlyList<string> ConnectionsShownFrom,
  IReadOnlyList<(string Source, string Target)> ConnectionsShownBetween,
  IReadOnlyList<string> FlowCollapsed,
  IReadOnlyList<string> FlowOpened);
