namespace VizArchitect.App.Cli.Output;

/// <summary>
/// A region, as a command prints it.
/// </summary>
/// <param name="Id">Its ID.</param>
/// <param name="Name">Its name.</param>
/// <param name="Description">Its description, if any.</param>
/// <param name="Shape">Its shape, such as <c>rectangle</c>; left out for a sub-region, which is shaped by its parent.</param>
/// <param name="Hollow">Whether it has an empty middle.</param>
/// <param name="Color">Its color, as <c>#RRGGBB</c>.</param>
/// <param name="Parent">The ID of the region it's in, if any.</param>
/// <param name="IsSubRegion">Whether it's a part its parent is divided into.</param>
/// <param name="SurroundedBy">The ID of the region right around it, if any.</param>
/// <param name="Middle">The ID of the region it surrounds, if any.</param>
/// <param name="Regions">The IDs of the regions right inside it.</param>
/// <param name="Nodes">The nodes placed in it.</param>
/// <param name="Levels">Its arrangement on each map level it was arranged on.</param>
/// <param name="Links">The connections that start or end at it.</param>
/// <param name="PlanStatus">Its statuses under the plan the command ran under, in lower case; left out with no plan.</param>
/// <param name="PlanProblem">Why its change in the plan no longer lines up, if it doesn't; left out otherwise.</param>
public sealed record RegionOutput(
  string Id,
  string Name,
  string? Description,
  string? Shape,
  bool Hollow,
  string Color,
  string? Parent,
  bool IsSubRegion,
  string? SurroundedBy,
  string? Middle,
  IReadOnlyList<string> Regions,
  IReadOnlyList<RegionNodeOutput> Nodes,
  IReadOnlyList<RegionLevelOutput> Levels,
  IReadOnlyList<LinkOutput> Links,
  IReadOnlyList<string>? PlanStatus = null,
  string? PlanProblem = null);
