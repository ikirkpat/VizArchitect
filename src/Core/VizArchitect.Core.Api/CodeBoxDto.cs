using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// One box on a code level.
/// </summary>
/// <param name="Ref">The build unit, package or node it stands for.</param>
/// <param name="Name">The name shown in it.</param>
/// <param name="KindLabel">The label shown above the name, such as «class» or «build unit».</param>
/// <param name="Kind">The node's kind, or null for a build unit or package.</param>
/// <param name="Ownership">Whose it is, compared with the build unit viewed.</param>
/// <param name="CanExpand">Whether it has contents (it isn't a member).</param>
/// <param name="IsExpanded">Whether it shows its contents in place.</param>
/// <param name="IsAtEdge">Whether it stands for a far end off this level.</param>
/// <param name="Children">The boxes it holds when expanded.</param>
/// <param name="LastGeneratedAt">For a build unit's box, when its code was last generated; otherwise null.</param>
/// <param name="CodeProblem">For a build unit's box, why its code wasn't found; otherwise null.</param>
/// <param name="IsMarkedNew">For a build unit's box, whether it's marked new this session.</param>
/// <param name="BaseTypes">For a type's box, what it inherits from and implements; null for other boxes and types with neither.</param>
/// <param name="Distance">How far it is from the scope looked at, through the system's tree; the map lays boxes out nearest first.</param>
/// <param name="Spot">Where its code is on this machine, or why it can't be opened; null when it has no code to open (a component, package, namespace or folder, or a build unit with no code path or a folder code path).</param>
/// <param name="Description">A planned code item's description; null otherwise.</param>
/// <param name="Details">A planned code item's detail fields, by name; null otherwise.</param>
/// <param name="PlanStatus">What the open plan does to it; null with no plan open.</param>
/// <param name="HasFlow">Whether it can be scoped into to see its method flow.</param>
/// <param name="DiffMarks">With a plan open, whether Show Only Diffs would hide it, for each Primarily Nodes and Show Removed setting.</param>
/// <param name="HasLeftOutNeighbors">In a diffs-only read, whether a line joins it to a box that was left out.</param>
/// <param name="Region">For a region's box, how it's drawn; otherwise null.</param>
public sealed record CodeBoxDto(
  CodeBoxRef Ref,
  string Name,
  string KindLabel,
  CodeNodeKind? Kind,
  CodeOwnership Ownership,
  bool CanExpand,
  bool IsExpanded,
  bool IsAtEdge,
  IReadOnlyList<CodeBoxDto> Children,
  DateTimeOffset? LastGeneratedAt,
  string? CodeProblem,
  bool IsMarkedNew,
  BaseTypesDto? BaseTypes = null,
  ScopeDistance Distance = ScopeDistance.InScope,
  CodeSpotDto? Spot = null,
  string? Description = null,
  IReadOnlyDictionary<string, string>? Details = null,
  PlanStatusDto? PlanStatus = null,
  bool HasFlow = false,
  DiffMarksDto DiffMarks = default,
  bool HasLeftOutNeighbors = false,
  RegionLookDto? Region = null);
