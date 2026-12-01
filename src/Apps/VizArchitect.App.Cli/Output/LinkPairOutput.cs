namespace VizArchitect.App.Cli.Output;

/// <summary>
/// A target point a link can end at, and the pattern it follows to get there.
/// </summary>
/// <param name="TargetPoint">The target integration point's ID.</param>
/// <param name="Pattern">The integration pattern's ID.</param>
public sealed record LinkPairOutput(string TargetPoint, string Pattern);
