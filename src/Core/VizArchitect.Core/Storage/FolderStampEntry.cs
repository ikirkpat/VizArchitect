namespace VizArchitect.Core.Storage;

/// <summary>
/// One file of a <see cref="FolderStamp"/>.
/// </summary>
/// <param name="RelativePath">The file's path inside the system folder, with <c>/</c> between folders.</param>
/// <param name="Size">Its size in bytes.</param>
/// <param name="LastWriteTimeUtc">When it was last written.</param>
public sealed record FolderStampEntry(string RelativePath, long Size, DateTime LastWriteTimeUtc);
