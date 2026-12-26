namespace VizArchitect.App.Cli.Output;

/// <summary>
/// A node a move took out of its region.
/// </summary>
/// <param name="Box">The node, written as a box.</param>
/// <param name="Name">Its name; its key when it isn't on this machine.</param>
/// <param name="Region">The ID of the region it was in.</param>
public sealed record DroppedPlacementOutput(string Box, string Name, string Region);
