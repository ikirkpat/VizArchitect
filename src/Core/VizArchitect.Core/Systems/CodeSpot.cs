using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// Where a type or member is written: its file, kept as a path inside the system's code location
/// so it works on every machine, and the line of its name.
/// </summary>
/// <param name="File">The file it's written in, inside the code location.</param>
/// <param name="Line">The 1-based line of its name in that file.</param>
public sealed record CodeSpot(CodePath File, int Line);
