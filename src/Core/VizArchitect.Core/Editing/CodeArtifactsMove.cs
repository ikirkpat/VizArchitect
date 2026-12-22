namespace VizArchitect.Core.Editing;

/// <summary>
/// The move of code artifacts the next save makes, after their place was changed.
/// </summary>
/// <param name="From">The folder they're in now: a code artifacts folder, or the system folder.</param>
/// <param name="To">The folder they'd be saved in: a code artifacts folder, or the system folder.</param>
/// <param name="FromHasData">Whether the folder they're in now holds any, so there's something to carry over.</param>
public sealed record CodeArtifactsMove(string From, string To, bool FromHasData);
