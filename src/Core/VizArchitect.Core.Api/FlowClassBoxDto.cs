namespace VizArchitect.Core.Api;

/// <summary>
/// A box in a method flow around a run of uses of one type's members.
/// </summary>
/// <param name="Id">Its ID in this flow, named by the nodes inside it.</param>
/// <param name="Label">Where the type lives, spelled out: <c>Build unit › Namespace.Type</c>, or the package and version for an outside type.</param>
/// <param name="Type">The type it stands for.</param>
/// <param name="CopyKey">What it stands for; every box of the same type has the same key.</param>
/// <param name="PlanStatus">What the open plan does to the type; null with no plan open.</param>
public sealed record FlowClassBoxDto(
  string Id,
  string Label,
  CodeBoxRef Type,
  string CopyKey,
  PlanStatusDto? PlanStatus);
