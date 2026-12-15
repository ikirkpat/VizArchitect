namespace VizArchitect.Core.Api;

/// <summary>
/// What one code level shows: its boxes, the lines between them, and the breadcrumb path down to
/// it.
/// </summary>
/// <param name="Boxes">The top boxes; expanded ones hold theirs.</param>
/// <param name="Lines">The lines between shown boxes, rolled up with counts.</param>
/// <param name="Path">The way down to the level, in the request's grouping: build unit or package, then each node.</param>
/// <param name="OpenedDiffs">
/// The boxes the request's <see cref="CodeMapRequest.OpenDiffs"/> opened, outermost first; null
/// when it wasn't asked.
/// </param>
/// <param name="CallStack">
/// The boxes on the level, at any depth, outermost first, that are or hold an item reached from
/// the request's starting boxes (see <see cref="DiffOpeningRequest"/>); empty with no starting
/// boxes; null when <see cref="CodeMapRequest.OpenDiffs"/> wasn't asked.
/// </param>
public sealed record CodeMapDto(
  IReadOnlyList<CodeBoxDto> Boxes,
  IReadOnlyList<CodeLineDto> Lines,
  IReadOnlyList<CodeCrumbDto> Path,
  IReadOnlyList<CodeBoxRef>? OpenedDiffs = null,
  IReadOnlyList<CodeBoxRef>? CallStack = null);
