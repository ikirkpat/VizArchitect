using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort;

/// <summary>
/// One public node a language adapter found: a namespace, folder, file, type or member.
/// </summary>
/// <param name="Key">Its key, unique within its project or package.</param>
/// <param name="Kind">Its language-neutral kind.</param>
/// <param name="KindLabel">The language's own name for its kind, such as «record».</param>
/// <param name="Name">The name the user sees.</param>
/// <param name="NamespaceParent">The node holding it when grouped by namespace, or null at the top.</param>
/// <param name="FolderParent">The node holding it when grouped by folder, or null at the top.</param>
/// <param name="Spot">
/// Where it's written, for a type or member of the project read; null for other nodes. A type
/// split over several files is written in the first of them by path order.
/// </param>
/// <param name="Details">
/// For a member, the details its language's planning help names (such as its parameters and
/// return type), as written in the code, so it can be planned from them; null for other nodes.
/// </param>
public sealed record CodeNodeInfo(
  CodeKey Key,
  CodeNodeKind Kind,
  string KindLabel,
  string Name,
  CodeKey? NamespaceParent,
  CodeKey? FolderParent,
  CodeSpotInfo? Spot = null,
  IReadOnlyDictionary<string, string>? Details = null);
