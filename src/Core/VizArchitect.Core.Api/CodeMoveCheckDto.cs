namespace VizArchitect.Core.Api;

/// <summary>
/// Whether a code item may move to one parent, and the build-unit links the move would add and
/// leave unused. Reading it changes nothing.
/// </summary>
/// <param name="RefusedReason">Why the move is refused; null when it's allowed.</param>
/// <param name="FromOwnerName">The name of the build unit or package the item leaves.</param>
/// <param name="LinksAdded">The "package reference" links the move would add between build units.</param>
/// <param name="LinksLeftUnused">The saved "package reference" links no code would use after the move.</param>
public sealed record CodeMoveCheckDto(
  string? RefusedReason,
  string FromOwnerName,
  IReadOnlyList<CodeMoveLinkDto> LinksAdded,
  IReadOnlyList<CodeMoveLinkDto> LinksLeftUnused);
