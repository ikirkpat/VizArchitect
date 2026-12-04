using VizArchitect.Core.CodeMaps;

namespace VizArchitect.Core.Flows;

/// <summary>
/// A box wrapping a run of method flow nodes that use members of one type.
/// </summary>
/// <param name="Id">Its ID, unique in the flow, that the nodes it wraps name.</param>
/// <param name="Type">The type whose members it wraps.</param>
/// <param name="CopyKey">What it stands for; every box of the same type has the same key.</param>
public sealed record FlowClassBox(string Id, CodeBoxKey Type, string CopyKey);
