using VizArchitect.Core.CodeMaps;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Finding;

/// <summary>
/// An item Find turned up: a component, a build unit, or a node of a build unit's code.
/// </summary>
/// <param name="Name">Its name.</param>
/// <param name="KindLabel">What kind of item it is, such as «component» or «class».</param>
/// <param name="Context">The names of the items holding it, from its component down.</param>
/// <param name="Place">Where it is, from the level being looked at.</param>
/// <param name="Level">The level it's a box on: null for the system's level.</param>
/// <param name="ItemId">The component's or build unit's ID; null for a code node.</param>
/// <param name="Box">The code node's box; null for a component or build unit.</param>
/// <param name="Kind">The code node's kind; null for a component or build unit.</param>
public sealed record FoundItem(
  string Name,
  string KindLabel,
  IReadOnlyList<string> Context,
  FoundPlace Place,
  CodeScope? Level,
  ItemId? ItemId,
  CodeBoxKey? Box,
  CodeNodeKind? Kind = null);
