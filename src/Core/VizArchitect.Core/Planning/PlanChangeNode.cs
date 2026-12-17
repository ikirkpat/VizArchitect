namespace VizArchitect.Core.Planning;

/// <summary>
/// One entry of a plan's change tree: an item the plan changes, or one holding a change, with the
/// changes inside it.
/// </summary>
/// <param name="Item">The item, at its place in the shown system.</param>
/// <param name="Name">Its name as the plan shows it.</param>
/// <param name="KindLabel">What kind of item it is, such as «component» or «class».</param>
/// <param name="Status">What the plan does to it, and whether that no longer lines up.</param>
/// <param name="What">A short note on a rename or move, such as "renamed from OrderService"; null when there's nothing to add.</param>
/// <param name="Children">The entries inside it.</param>
/// <param name="IsOwnChange">
/// Whether the plan changes the item itself (its own entry, a flag, a link a move took along, or a
/// type whose member has its own entry), rather than only holding changes.
/// </param>
/// <param name="Follows">For a link change that came with a code item's move, the moved item, at its place in the shown system; otherwise null.</param>
public sealed record PlanChangeNode(
  PlanItemRef Item,
  string Name,
  string KindLabel,
  PlanStatusSet Status,
  string? What,
  IReadOnlyList<PlanChangeNode> Children,
  bool IsOwnChange,
  PlanItemRef? Follows = null);
