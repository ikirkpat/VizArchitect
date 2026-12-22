namespace VizArchitect.Core.Editing;

/// <summary>
/// One code artifacts folder this machine keeps.
/// </summary>
/// <param name="SystemFile">The full path of the system file it's kept for.</param>
/// <param name="Folder">The folder's full path.</param>
/// <param name="SizeBytes">The size of its code artifact files.</param>
/// <param name="SystemFileFound">Whether the system file is still there.</param>
public sealed record MachineCodeArtifactsEntry(string SystemFile, string Folder, long SizeBytes, bool SystemFileFound);
