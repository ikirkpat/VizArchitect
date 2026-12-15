using VizArchitect.Core.CodeMaps;

namespace VizArchitect.Core.Planning;

/// <summary>
/// A code level with the open plan's diff boxes opened, which boxes that opened, and which boxes
/// on it are on the call stack from the starting boxes.
/// </summary>
/// <param name="Map">The level, built with the opened boxes expanded.</param>
/// <param name="Opened">The boxes opened, outermost first; empty when none was closed.</param>
/// <param name="CallStack">
/// The boxes on the level, at any depth, outermost first, that are or hold an item reached from the
/// starting boxes; empty with no starting boxes.
/// </param>
public sealed record DiffOpeningResult(CodeMap Map, IReadOnlyList<CodeBoxKey> Opened, IReadOnlyList<CodeBoxKey> CallStack);
