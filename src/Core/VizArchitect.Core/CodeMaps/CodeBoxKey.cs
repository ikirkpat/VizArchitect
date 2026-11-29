using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// Names one box on a code level: a build unit or package itself (no key), or a node inside it.
/// </summary>
/// <param name="Owner">The build unit or package.</param>
/// <param name="Key">The node's key, or null for the build unit or package itself.</param>
public sealed record CodeBoxKey(CodeOwner Owner, CodeKey? Key);
