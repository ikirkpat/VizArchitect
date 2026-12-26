using VizArchitect.Core.Planning;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// One box on a code level.
/// </summary>
/// <param name="Key">The build unit, package or node it stands for.</param>
/// <param name="Name">The name shown in it.</param>
/// <param name="KindLabel">The label shown above the name, such as «class».</param>
/// <param name="Kind">The node's kind, or null for a build unit or package.</param>
/// <param name="Ownership">Whose it is, compared with the build unit viewed.</param>
/// <param name="CanExpand">Whether it has contents to open or expand.</param>
/// <param name="IsExpanded">Whether it shows its contents in place.</param>
/// <param name="IsAtEdge">Whether it stands for a far end off this level.</param>
/// <param name="Children">The boxes it holds when expanded.</param>
/// <param name="Status">For a build unit's box, its generated code's status; otherwise null.</param>
/// <param name="BaseTypes">For a type's box, what it inherits from and implements; null for other boxes and types with neither.</param>
/// <param name="Distance">For a box at the top of the level, how far it is from the scope; set once the level's boxes are known.</param>
/// <param name="IsContext">
/// Whether it's a box around nodes from outside the scope (their component, build unit, namespace
/// or folder), shown to say where they are. It starts open, until the user collapses it.
/// </param>
/// <param name="PlanStatus">Its statuses under the open plan; null with no plan open.</param>
/// <param name="HasFlow">Whether it is one of the system's members with a method flow to scope into.</param>
/// <param name="Description">For a code node's box, the node's description; otherwise null.</param>
/// <param name="Details">For a code node's box, the node's details by field name; otherwise null.</param>
/// <param name="Region">For a region's box, how it's drawn; otherwise null.</param>
public sealed record CodeMapBox(
  CodeBoxKey Key,
  string Name,
  string KindLabel,
  CodeNodeKind? Kind,
  CodeOwnership Ownership,
  bool CanExpand,
  bool IsExpanded,
  bool IsAtEdge,
  IReadOnlyList<CodeMapBox> Children,
  BuildUnitStatus? Status,
  CodeBaseTypes? BaseTypes = null,
  ScopeDistance Distance = ScopeDistance.InScope,
  bool IsContext = false,
  PlanStatusSet? PlanStatus = null,
  bool HasFlow = false,
  string? Description = null,
  IReadOnlyDictionary<string, string>? Details = null,
  RegionLook? Region = null);
