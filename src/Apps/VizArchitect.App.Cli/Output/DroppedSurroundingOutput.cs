namespace VizArchitect.App.Cli.Output;

/// <summary>
/// A region that left another's hollow middle.
/// </summary>
/// <param name="Outer">The ID of the region that was around it.</param>
/// <param name="Inner">The region's ID.</param>
public sealed record DroppedSurroundingOutput(string Outer, string Inner);
