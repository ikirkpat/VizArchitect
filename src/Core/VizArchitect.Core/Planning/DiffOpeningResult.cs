using VizArchitect.Core.CodeMaps;

namespace VizArchitect.Core.Planning;

/// <summary>
/// A code level with the open plan's diff boxes opened, and which boxes that opened.
/// </summary>
/// <param name="Map">The level, built with the opened boxes expanded.</param>
/// <param name="Opened">The boxes opened, outermost first; empty when none was closed.</param>
public sealed record DiffOpeningResult(CodeMap Map, IReadOnlyList<CodeBoxKey> Opened);
