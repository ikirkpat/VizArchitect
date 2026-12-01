namespace VizArchitect.CodePort;

/// <summary>
/// Where a type or member is written: the file holding it and the line of its name.
/// </summary>
/// <param name="FilePath">The full path of the file it's written in.</param>
/// <param name="Line">The 1-based line of its name in that file.</param>
public sealed record CodeSpotInfo(string FilePath, int Line);
