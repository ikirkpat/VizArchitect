using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Storage;

/// <summary>
/// One step of a method flow, as the code file holds it. A member use names the member it uses as
/// a link's target is named: a node of a build unit (by component and build unit ID) or of an
/// external package (by its key).
/// </summary>
/// <param name="Key">The step's key, unique within its member's flow.</param>
/// <param name="Kind">What kind of step it is.</param>
/// <param name="UsesComponentId">For a member use of a build unit's member, that build unit's component ID.</param>
/// <param name="UsesBuildUnitId">For a member use of a build unit's member, that build unit's ID.</param>
/// <param name="UsesPackage">For a member use of a package's member, the package's key.</param>
/// <param name="Uses">For a member use, the key of the member it uses.</param>
/// <param name="UsesKind">For a member use, the kind of item it uses.</param>
/// <param name="Text">A decision's or loop's condition, or an exit's keyword.</param>
/// <param name="Name">An inner function's name.</param>
/// <param name="Line">The 1-based line where it's written, or 0 for a planned step.</param>
/// <param name="Branches">The steps inside it, one list per branch.</param>
public sealed record FlowStepFileDocument(
  string Key,
  FlowNodeKind Kind,
  string? UsesComponentId,
  string? UsesBuildUnitId,
  string? UsesPackage,
  string? Uses,
  ItemKind? UsesKind,
  string? Text,
  string? Name,
  int Line,
  IReadOnlyList<FlowBranchFileDocument>? Branches);
