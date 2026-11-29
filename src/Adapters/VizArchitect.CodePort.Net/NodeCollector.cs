using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// Collects nodes by key, keeping the first one added for each key.
/// </summary>
internal sealed class NodeCollector
{
  private readonly Dictionary<CodeKey, CodeNodeInfo> nodes = new Dictionary<CodeKey, CodeNodeInfo>();
  private readonly List<CodeNodeInfo> ordered = new List<CodeNodeInfo>();

  /// <summary>The nodes collected, in the order they were first added.</summary>
  public IReadOnlyList<CodeNodeInfo> Nodes => ordered;

  /// <summary>Whether a node with this key is already collected.</summary>
  public bool Has(CodeKey key) => nodes.ContainsKey(key);

  /// <summary>Adds the node unless one with its key is already there.</summary>
  public void Add(CodeNodeInfo node)
  {
    if (nodes.TryAdd(node.Key, node))
    {
      ordered.Add(node);
    }
  }
}
