using VizArchitect.Core.CodeMaps;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Finding;

/// <summary>
/// An item Find turned up: a component, a build unit, a node of a build unit's code, or a region.
/// </summary>
/// <param name="Name">Its name.</param>
/// <param name="KindLabel">What kind of item it is, such as «component» or «class».</param>
/// <param name="Context">The names of the items holding it, from its component down; for a region, those of the regions around it.</param>
/// <param name="Place">Where it is, from the level being looked at.</param>
/// <param name="Level">The level it's a box on: null for the system's level.</param>
/// <param name="ItemId">The component's or build unit's ID; null for a code node or region.</param>
/// <param name="Box">The code node's or region's box; null for a component or build unit.</param>
/// <param name="Kind">The code node's kind; null for anything else.</param>
/// <param name="ComponentId">The ID of a build unit's component; null for anything else.</param>
public sealed record FoundItem(
  string Name,
  string KindLabel,
  IReadOnlyList<string> Context,
  FoundPlace Place,
  CodeScope? Level,
  ItemId? ItemId,
  CodeBoxKey? Box,
  CodeNodeKind? Kind = null,
  ItemId? ComponentId = null);
