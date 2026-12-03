using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

public sealed partial class SoftwareSystem
{
  /// <summary>
  /// The method flow of a member of a build unit's code or a package; null when there's no such
  /// member, or it has no flow.
  /// </summary>
  public MethodFlow? FlowOf(CodeOwner owner, CodeKey member)
  {
    CodeNode? node = CodeNodeOf(owner, member);
    return node?.Flow;
  }
}
