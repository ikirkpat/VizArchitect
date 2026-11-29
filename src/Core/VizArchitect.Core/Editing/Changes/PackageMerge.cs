using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Merges the packages a run read into the ones the system has, one per key, then keeps in each
/// only the nodes some code link still ends at, with the namespaces and types holding them. A
/// package left with nothing is dropped.
/// </summary>
public static class PackageMerge
{
  /// <summary>
  /// The packages to keep after a run.
  /// </summary>
  /// <param name="existing">The packages the system has now.</param>
  /// <param name="read">The packages the run read, with the nodes it touched.</param>
  /// <param name="links">Every link in the system once the run's contents are set.</param>
  public static IReadOnlyList<ExternalPackage> Merge(
    IReadOnlyList<ExternalPackage> existing,
    IReadOnlyList<ExternalPackage> read,
    IEnumerable<Integration> links)
  {
    Dictionary<string, HashSet<CodeKey>> targetsByPackage = TargetsByPackage(links);
    List<ExternalPackage> kept = new List<ExternalPackage>();

    IEnumerable<string> keys = existing.Select(package => package.Key)
      .Concat(read.Select(package => package.Key))
      .Distinct();

    foreach (string key in keys)
    {
      ExternalPackage? package = Combined(key, existing, read, targetsByPackage);
      if (package is not null)
      {
        kept.Add(package);
      }
    }

    return kept;
  }

  private static ExternalPackage? Combined(
    string key,
    IReadOnlyList<ExternalPackage> existing,
    IReadOnlyList<ExternalPackage> read,
    Dictionary<string, HashSet<CodeKey>> targetsByPackage)
  {
    if (!targetsByPackage.TryGetValue(key, out HashSet<CodeKey>? targets))
    {
      return null;
    }

    ExternalPackage? before = existing.FirstOrDefault(package => package.Key == key);
    ExternalPackage? now = read.FirstOrDefault(package => package.Key == key);
    ExternalPackage shape = (now ?? before)!;

    IEnumerable<CodeNode> nodesBefore = before?.Nodes ?? Array.Empty<CodeNode>();
    IEnumerable<CodeNode> nodesNow = now?.Nodes ?? Array.Empty<CodeNode>();
    Dictionary<CodeKey, CodeNode> nodes = new Dictionary<CodeKey, CodeNode>();
    foreach (CodeNode node in nodesBefore.Concat(nodesNow))
    {
      nodes[node.Key] = node;
    }

    IReadOnlyList<CodeNode> used = NodesHolding(targets, nodes);
    if (used.Count == 0)
    {
      return null;
    }

    return new ExternalPackage(shape.Name, shape.Version, shape.IsPlatform, used);
  }

  // The nodes links end at, and every namespace and type holding them, in their first order.
  private static IReadOnlyList<CodeNode> NodesHolding(HashSet<CodeKey> targets, Dictionary<CodeKey, CodeNode> nodes)
  {
    HashSet<CodeKey> used = new HashSet<CodeKey>();
    foreach (CodeKey target in targets)
    {
      CodeKey? current = target;
      while (current is not null && nodes.TryGetValue(current, out CodeNode? node) && used.Add(current))
      {
        current = node.NamespaceParent;
      }
    }

    return nodes.Values.Where(node => used.Contains(node.Key)).ToList();
  }

  private static Dictionary<string, HashSet<CodeKey>> TargetsByPackage(IEnumerable<Integration> links)
  {
    Dictionary<string, HashSet<CodeKey>> targets = new Dictionary<string, HashSet<CodeKey>>();
    foreach (Integration link in links)
    {
      string? packageKey = link.Target.CodeOwner?.PackageKey;
      if (packageKey is null)
      {
        continue;
      }

      if (!targets.TryGetValue(packageKey, out HashSet<CodeKey>? keys))
      {
        keys = new HashSet<CodeKey>();
        targets[packageKey] = keys;
      }

      keys.Add(link.Target.CodeKey!);
    }

    return targets;
  }
}
