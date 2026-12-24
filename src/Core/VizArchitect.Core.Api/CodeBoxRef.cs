using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// Names one box on a code level: a build unit, package, region or other owner itself, or a
/// node inside it.
/// </summary>
/// <param name="Owner">The build unit or package.</param>
/// <param name="Key">The node's key, or null for the build unit or package itself.</param>
public readonly record struct CodeBoxRef(CodeOwnerRef Owner, CodeKey? Key)
{
  /// <summary>
  /// The build unit or package itself.
  /// </summary>
  public static CodeBoxRef ForOwner(CodeOwnerRef owner) => new CodeBoxRef(owner, null);

  /// <summary>
  /// The node with this key in this build unit or package.
  /// </summary>
  public static CodeBoxRef ForNode(CodeOwnerRef owner, CodeKey key) => new CodeBoxRef(owner, key);
}
