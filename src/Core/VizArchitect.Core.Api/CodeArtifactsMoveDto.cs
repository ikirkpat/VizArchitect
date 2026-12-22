namespace VizArchitect.Core.Api;

/// <summary>
/// The move of code artifacts the next save makes, after their place was changed, so the person
/// saving can choose what happens to the ones already there.
/// </summary>
/// <param name="From">The folder they're in now: a code artifacts folder, or the system folder.</param>
/// <param name="To">The folder they'd be saved in: a code artifacts folder, or the system folder.</param>
/// <param name="FromHasData">Whether the folder they're in now holds any, so there's something to carry over.</param>
public sealed record CodeArtifactsMoveDto(string From, string To, bool FromHasData);
