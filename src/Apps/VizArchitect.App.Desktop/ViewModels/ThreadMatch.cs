using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// A thread on a level, with the boxes and lines the level draws for its targets. Targets the
/// level doesn't draw (hidden, inside a closed box, left out by Diffs Only, or not on the level)
/// are left out.
/// </summary>
/// <param name="Thread">The thread.</param>
/// <param name="BoxKeys">The keys of the drawn boxes it's on, in its targets' order.</param>
/// <param name="Lines">The drawn lines it's on, in its targets' order.</param>
public sealed record ThreadMatch(ThreadDto Thread, IReadOnlyList<string> BoxKeys, IReadOnlyList<MapLineViewModel> Lines);
