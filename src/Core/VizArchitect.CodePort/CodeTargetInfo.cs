using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort;

/// <summary>
/// The node a link ends at, and where it is: in the project read (neither path nor package set),
/// in another project, or in a package.
/// </summary>
/// <param name="Key">The node's key, in the project or package holding it.</param>
/// <param name="Kind">Whether the node is a type or a member.</param>
/// <param name="ProjectPath">The full path of the other project holding it, or null.</param>
/// <param name="PackageKey">The key (<c>name@version</c>) of the package holding it, or null.</param>
public sealed record CodeTargetInfo(CodeKey Key, CodeNodeKind Kind, string? ProjectPath, string? PackageKey);
