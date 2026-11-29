using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort;

/// <summary>
/// One link a language adapter found, from a public node of the project read to a node anywhere.
/// </summary>
/// <param name="Kind">Whether it's a call, an inheritance or an implementation.</param>
/// <param name="SourceKey">The key of the public node it starts at, in the project read.</param>
/// <param name="Target">The node it ends at, and where that node is.</param>
public sealed record CodeLinkInfo(CodeLinkKind Kind, CodeKey SourceKey, CodeTargetInfo Target);
