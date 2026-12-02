using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// One kind of code item a plan can add, with the language's labels for it.
/// </summary>
/// <param name="Kind">The language-neutral kind.</param>
/// <param name="Labels">The language's labels for it, such as "class" or "interface", in the order they're offered.</param>
/// <param name="Details">The detail fields an item of this kind can have, beyond its name and description.</param>
public sealed record PlanningKindDto(
  CodeNodeKind Kind,
  IReadOnlyList<string> Labels,
  IReadOnlyList<PlanningDetailDto> Details);
