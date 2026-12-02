using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort;

/// <summary>
/// One kind of code item a language has, with its own words for it and the details it can carry.
/// </summary>
/// <param name="Kind">The language-neutral kind.</param>
/// <param name="Labels">The language's labels for it, such as «class» or «interface», in the order they're offered.</param>
/// <param name="Details">The detail fields an item of this kind can have, beyond its name and description.</param>
public sealed record CodeKindHelp(
  CodeNodeKind Kind,
  IReadOnlyList<string> Labels,
  IReadOnlyList<CodeDetailField> Details);
