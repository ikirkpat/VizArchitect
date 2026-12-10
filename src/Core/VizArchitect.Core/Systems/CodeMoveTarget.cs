using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// Where a code item could move: a node of a build unit or package, or its top.
/// </summary>
/// <param name="Owner">The build unit or package.</param>
/// <param name="Parent">The node it would go in, or null for the top.</param>
public sealed record CodeMoveTarget(CodeOwner Owner, CodeKey? Parent);
