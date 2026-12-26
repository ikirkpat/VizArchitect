namespace VizArchitect.App.Cli.Output;

/// <summary>
/// A node placed in a region.
/// </summary>
/// <param name="Box">The node, written as a box.</param>
/// <param name="Name">Its name; its key when it isn't on this machine.</param>
/// <param name="IsOnThisMachine">Whether it was found; a code item isn't until its code is read here.</param>
public sealed record RegionNodeOutput(string Box, string Name, bool IsOnThisMachine);
