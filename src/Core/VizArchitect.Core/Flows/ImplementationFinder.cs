using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Flows;

/// <summary>
/// Finds the members a call could end up in when the code to run is only known when the program
/// runs: for a member of an interface or a base type, the member with the same shown name in each
/// type that implements or inherits it, directly or further down, as the "implements" and
/// "inherits" links found in code join them.
/// </summary>
public sealed class ImplementationFinder
{
  private readonly CodeIndex index;

  /// <summary>Finds implementations in this indexed code.</summary>
  public ImplementationFinder(CodeIndex index)
  {
    this.index = index;
  }

  /// <summary>
  /// The members that implement or override this one, in the order their types were found; empty
  /// when no type implements or inherits its type.
  /// </summary>
  public IReadOnlyList<CodeBoxKey> ImplementationsOf(CodeBoxKey member)
  {
    CodeNode? node = index.NodeOf(member.Owner, member.Key!);
    if (node?.NamespaceParent is null)
    {
      return Array.Empty<CodeBoxKey>();
    }

    List<CodeBoxKey> found = new List<CodeBoxKey>();
    foreach (CodeBoxKey type in DerivedTypesOf(new CodeBoxKey(member.Owner, node.NamespaceParent)))
    {
      CodeNode? match = index.ChildrenOf(type.Owner, type.Key, CodeGrouping.Namespace)
        .FirstOrDefault(child => child.Kind == node.Kind && child.Name == node.Name);
      if (match is not null)
      {
        found.Add(new CodeBoxKey(type.Owner, match.Key));
      }
    }

    return found;
  }

  // Every type that inherits or implements this one, nearest first, each once.
  private List<CodeBoxKey> DerivedTypesOf(CodeBoxKey type)
  {
    List<CodeBoxKey> derived = new List<CodeBoxKey>();
    HashSet<CodeBoxKey> seen = new HashSet<CodeBoxKey> { type };
    Queue<CodeBoxKey> toVisit = new Queue<CodeBoxKey>();
    toVisit.Enqueue(type);
    while (toVisit.Count > 0)
    {
      CodeBoxKey current = toVisit.Dequeue();
      foreach (Integration link in index.DerivedTypeLinksOf(current.Owner, current.Key!))
      {
        CodeBoxKey next = new CodeBoxKey(link.Source.CodeOwner!, link.Source.CodeKey!);
        if (seen.Add(next))
        {
          derived.Add(next);
          toVisit.Enqueue(next);
        }
      }
    }

    return derived;
  }
}
