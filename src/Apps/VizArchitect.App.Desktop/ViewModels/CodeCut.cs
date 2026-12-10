using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The code item cut for a move under the open plan, until it's pasted, another is cut, Esc is
/// pressed or the plan closes. Screen state, never saved.
/// </summary>
/// <param name="Node">The cut item.</param>
/// <param name="Name">Its name, for messages.</param>
/// <param name="Targets">Where it may go, as Core said in the background; null while that's still being checked.</param>
public sealed record CodeCut(CodeBoxRef Node, string Name, CodeMoveTargetsDto? Targets);
