using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One line of the change list, as a view mode lays it out: the entry it stands for, the path of
/// the entries above it when the mode writes one, and the lines inside it.
/// </summary>
/// <param name="Change">The entry it stands for: for a folded line, the last entry of its run.</param>
/// <param name="Path">The names of the entries it stands in for or sits under, such as "Endpoints/Classrooms/"; null when it has none.</param>
/// <param name="Children">The lines inside it.</param>
public sealed record PlanChangeLine(
  PlanChangeDto Change,
  string? Path,
  IReadOnlyList<PlanChangeLine> Children);
