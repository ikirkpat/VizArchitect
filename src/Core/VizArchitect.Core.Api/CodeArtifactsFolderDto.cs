namespace VizArchitect.Core.Api;

/// <summary>
/// One code artifacts folder this machine keeps for a system set to This machine only.
/// </summary>
/// <param name="SystemFile">The full path of the system file it's kept for.</param>
/// <param name="Folder">The folder's full path.</param>
/// <param name="SizeBytes">The size of its code artifact files, in bytes.</param>
/// <param name="SystemFileFound">Whether the system file is still there; a folder whose system is gone can be cleared safely.</param>
public sealed record CodeArtifactsFolderDto(string SystemFile, string Folder, long SizeBytes, bool SystemFileFound);
