using System.Collections.Concurrent;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// Indexes a system's generated code for building code levels: every build unit's and package's
/// nodes by key, each node's children and ancestors in each grouping, and the code links by the
/// build unit or package at each end. Built once per system state and read only, so the children
/// and ancestors it works out on first use are kept, and it's safe to read from several threads.
/// </summary>
public sealed class CodeIndex
{
  private readonly Dictionary<CodeOwner, OwnerCode> owners = new Dictionary<CodeOwner, OwnerCode>();
  private readonly List<Integration> links = new List<Integration>();
  private readonly Dictionary<CodeOwner, List<int>> linkPositionsByOwner = new Dictionary<CodeOwner, List<int>>();
  private readonly ILookup<CodeBoxKey, Integration> baseTypeLinks;
  private readonly ILookup<CodeBoxKey, Integration> derivedTypeLinks;
  private readonly ILookup<CodeBoxKey, Integration> linksByEnd;
  private readonly ConcurrentDictionary<AncestorsKey, IReadOnlyList<CodeKey>> ancestors =
    new ConcurrentDictionary<AncestorsKey, IReadOnlyList<CodeKey>>();

  /// <summary>
  /// Indexes the system's code as it is now.
  /// </summary>
  public CodeIndex(SoftwareSystem system)
  {
    foreach (BuildUnit buildUnit in system.Components.SelectMany(component => component.BuildUnits))
    {
      CodeOwner owner = CodeOwner.ForBuildUnit(buildUnit.ComponentId, buildUnit.Id);
      IReadOnlyList<CodeNode> nodes = buildUnit.Code?.Nodes ?? Array.Empty<CodeNode>();
      owners[owner] = new OwnerCode(nodes, false, false);
    }

    foreach (ExternalPackage package in system.ExternalPackages)
    {
      owners[CodeOwner.ForPackage(package.Key)] = new OwnerCode(package.Nodes, true, package.IsPlatform);
    }

    links.AddRange(system.AllLinks().Where(link => link.Source.IsCode));
    IndexLinkPositions();
    List<Integration> typeLinks = links
      .Where(link => link.PatternId == IntegrationCatalog.InheritsId || link.PatternId == IntegrationCatalog.ImplementsId)
      .ToList();
    baseTypeLinks = typeLinks.ToLookup(link => new CodeBoxKey(link.Source.CodeOwner!, link.Source.CodeKey!));
    derivedTypeLinks = typeLinks
      .Where(link => link.Target.IsCode)
      .ToLookup(link => new CodeBoxKey(link.Target.CodeOwner!, link.Target.CodeKey!));
    linksByEnd = links
      .SelectMany(link => CodeEndsOf(link).Select(end => (End: end, Link: link)))
      .ToLookup(pair => pair.End, pair => pair.Link);
  }

  /// <summary>
  /// The links found in code with this node at either end, in the order they were found.
  /// </summary>
  public IEnumerable<Integration> LinksAt(CodeBoxKey node)
  {
    return linksByEnd[node];
  }

  /// <summary>
  /// The inherits and implements links from a type, in the order they were found, whatever
  /// build unit or package their targets are in.
  /// </summary>
  public IEnumerable<Integration> BaseTypeLinksOf(CodeOwner owner, CodeKey key)
  {
    return baseTypeLinks[new CodeBoxKey(owner, key)];
  }

  /// <summary>
  /// The inherits and implements links to a type, from the types that inherit or implement it, in
  /// the order they were found.
  /// </summary>
  public IEnumerable<Integration> DerivedTypeLinksOf(CodeOwner owner, CodeKey key)
  {
    return derivedTypeLinks[new CodeBoxKey(owner, key)];
  }

  /// <summary>
  /// Every link found in code with at least one end held by one of these build units or packages,
  /// in the order they were found.
  /// </summary>
  public IEnumerable<Integration> LinksTouching(IReadOnlyCollection<CodeOwner> touched)
  {
    SortedSet<int> positions = new SortedSet<int>();
    foreach (CodeOwner owner in touched)
    {
      if (linkPositionsByOwner.TryGetValue(owner, out List<int>? ownerPositions))
      {
        positions.UnionWith(ownerPositions);
      }
    }

    return positions.Select(position => links[position]);
  }

  // The nodes at a link's ends, each once: a link from a node to itself counts once.
  private static IEnumerable<CodeBoxKey> CodeEndsOf(Integration link)
  {
    List<CodeBoxKey> ends = new List<CodeBoxKey>();
    foreach (LinkEnd end in new[] { link.Source, link.Target })
    {
      if (end.CodeOwner is null || end.CodeKey is null)
      {
        continue;
      }

      CodeBoxKey key = new CodeBoxKey(end.CodeOwner, end.CodeKey);
      if (!ends.Contains(key))
      {
        ends.Add(key);
      }
    }

    return ends;
  }

  /// <summary>Whether the build unit or package is in the system.</summary>
  public bool Has(CodeOwner owner) => owners.ContainsKey(owner);

  /// <summary>Whether the owner is one of the platform's own libraries.</summary>
  public bool IsPlatform(CodeOwner owner) => owners.TryGetValue(owner, out OwnerCode? code) && code.IsPlatform;

  /// <summary>The node with this key in this build unit or package, or null.</summary>
  public CodeNode? NodeOf(CodeOwner owner, CodeKey key)
  {
    if (!owners.TryGetValue(owner, out OwnerCode? code))
    {
      return null;
    }

    code.Nodes.TryGetValue(key, out CodeNode? node);
    return node;
  }

  /// <summary>The type a member is written in, or null when the member isn't found.</summary>
  public CodeBoxKey? TypeHolding(CodeBoxKey member)
  {
    CodeNode? node = member.Key is null ? null : NodeOf(member.Owner, member.Key);
    return node?.NamespaceParent is null ? null : new CodeBoxKey(member.Owner, node.NamespaceParent);
  }

  /// <summary>
  /// The nodes directly inside a node (or at the top, for a null key) in this grouping, in the
  /// order the language adapter found them. Packages are always grouped by namespace.
  /// </summary>
  public IReadOnlyList<CodeNode> ChildrenOf(CodeOwner owner, CodeKey? key, CodeGrouping grouping)
  {
    if (!owners.TryGetValue(owner, out OwnerCode? code))
    {
      return Array.Empty<CodeNode>();
    }

    return code.ChildrenOf(key, GroupingFor(owner, grouping));
  }

  // The node holding a node in this grouping, or null at the top.
  private CodeKey? ParentOf(CodeOwner owner, CodeKey key, CodeGrouping grouping)
  {
    CodeNode? node = NodeOf(owner, key);
    return node?.ParentIn(GroupingFor(owner, grouping));
  }

  /// <summary>
  /// The nodes holding a node in this grouping, from the top down, without the node itself.
  /// </summary>
  public IReadOnlyList<CodeKey> AncestorsOf(CodeOwner owner, CodeKey key, CodeGrouping grouping)
  {
    AncestorsKey ancestorsKey = new AncestorsKey(owner, key, grouping);
    return ancestors.GetOrAdd(ancestorsKey, _ => FindAncestorsOf(owner, key, grouping));
  }

  private List<CodeKey> FindAncestorsOf(CodeOwner owner, CodeKey key, CodeGrouping grouping)
  {
    List<CodeKey> found = new List<CodeKey>();
    CodeKey? parent = ParentOf(owner, key, grouping);
    while (parent is not null && !found.Contains(parent))
    {
      found.Insert(0, parent);
      parent = ParentOf(owner, parent, grouping);
    }

    return found;
  }

  // Each link's position, under the build unit or package at each of its ends, once per owner.
  private void IndexLinkPositions()
  {
    for (int position = 0; position < links.Count; position++)
    {
      Integration link = links[position];
      AddLinkPosition(link.Source.CodeOwner!, position);
      if (link.Target.CodeOwner is CodeOwner targetOwner && targetOwner != link.Source.CodeOwner)
      {
        AddLinkPosition(targetOwner, position);
      }
    }
  }

  private void AddLinkPosition(CodeOwner owner, int position)
  {
    if (!linkPositionsByOwner.TryGetValue(owner, out List<int>? positions))
    {
      positions = new List<int>();
      linkPositionsByOwner[owner] = positions;
    }

    positions.Add(position);
  }

  private CodeGrouping GroupingFor(CodeOwner owner, CodeGrouping grouping)
  {
    if (owners.TryGetValue(owner, out OwnerCode? code) && code.IsPackage)
    {
      return CodeGrouping.Namespace;
    }

    return grouping;
  }

  private sealed class OwnerCode
  {
    private readonly IReadOnlyList<CodeNode> ordered;
    private readonly ConcurrentDictionary<CodeGrouping, ILookup<CodeKey?, CodeNode>> childrenByGrouping =
      new ConcurrentDictionary<CodeGrouping, ILookup<CodeKey?, CodeNode>>();

    public OwnerCode(IReadOnlyList<CodeNode> nodes, bool isPackage, bool isPlatform)
    {
      ordered = nodes;
      IsPackage = isPackage;
      IsPlatform = isPlatform;
      Nodes = nodes.ToDictionary(node => node.Key);
    }

    public bool IsPackage { get; }

    public bool IsPlatform { get; }

    public Dictionary<CodeKey, CodeNode> Nodes { get; }

    public IReadOnlyList<CodeNode> ChildrenOf(CodeKey? key, CodeGrouping grouping)
    {
      ILookup<CodeKey?, CodeNode> children = childrenByGrouping.GetOrAdd(grouping, FindChildrenIn);
      return children[key].ToList();
    }

    private ILookup<CodeKey?, CodeNode> FindChildrenIn(CodeGrouping grouping)
    {
      return ordered
        .Where(node => BelongsTo(node.Kind, grouping))
        .ToLookup(node => node.ParentIn(grouping));
    }

    // Folders and files only show when grouping by folder; namespaces only when grouping by
    // namespace. Types and members show in both.
    private static bool BelongsTo(CodeNodeKind kind, CodeGrouping grouping)
    {
      if (grouping == CodeGrouping.Folder)
      {
        return kind != CodeNodeKind.Namespace;
      }

      return kind != CodeNodeKind.Folder && kind != CodeNodeKind.File;
    }
  }

  private sealed record AncestorsKey(CodeOwner Owner, CodeKey Key, CodeGrouping Grouping);
}
