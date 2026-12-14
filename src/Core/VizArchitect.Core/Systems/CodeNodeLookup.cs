using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// Finding a code node by its key in a build unit's or package's nodes without going through them
/// one by one.
/// </summary>
internal static class CodeNodeLookup
{
  /// <summary>
  /// The nodes by key. A key is unique within its owner; if one repeats anyway, the first node with
  /// it is kept, as a search in list order would find.
  /// </summary>
  public static IReadOnlyDictionary<CodeKey, CodeNode> FirstByKey(IReadOnlyList<CodeNode> nodes)
  {
    Dictionary<CodeKey, CodeNode> byKey = new Dictionary<CodeKey, CodeNode>(nodes.Count);
    foreach (CodeNode node in nodes)
    {
      byKey.TryAdd(node.Key, node);
    }

    return byKey;
  }
}
