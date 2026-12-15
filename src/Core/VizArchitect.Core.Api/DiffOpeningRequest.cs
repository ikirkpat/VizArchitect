namespace VizArchitect.Core.Api;

/// <summary>
/// Asks a code map read to open the open plan's diff boxes: at every depth, each closed box that
/// has contents and a diff plan status, as if it were in the request's expanded boxes.
/// </summary>
/// <param name="StartingBoxes">
/// The boxes to trace links from: only diff boxes that are one of them, are inside one, or hold
/// something reached from them through links open. Empty means every diff box opens.
/// </param>
public sealed record DiffOpeningRequest(IReadOnlyList<CodeBoxRef> StartingBoxes);
