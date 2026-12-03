using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort;

/// <summary>
/// What one public member's code does, step by step in the order it's written: the members it
/// uses, its decisions, loops, try blocks, exits and inner functions. What a hidden helper it calls
/// does is in line where the helper is called.
/// </summary>
/// <param name="Member">The key of the member whose code this is, in the project read.</param>
/// <param name="Steps">Its steps, in the order they're written.</param>
public sealed record CodeFlowInfo(CodeKey Member, IReadOnlyList<CodeStepInfo> Steps);
