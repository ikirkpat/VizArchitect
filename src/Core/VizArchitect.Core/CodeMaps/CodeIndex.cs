using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// Indexes a system's generated code for building code levels: every build unit's and package's
/// nodes by key, and each node's children in each grouping. Built once per system state and read
/// only.
/// </summary>
public sealed class CodeIndex
{
  private readonly Dictionary<CodeOwner, OwnerCode> owners = new Dictionary<CodeOwner, OwnerCode>();
  private readonly List<Integration> links = new List<Integration>();
  private readonly ILookup<CodeBoxKey, Integration> baseTypeLinks;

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
    baseTypeLinks = links
      .Where(link => link.PatternId == IntegrationCatalog.InheritsId || link.PatternId == IntegrationCatalog.ImplementsId)
      .ToLookup(link => new CodeBoxKey(link.Source.CodeOwner!, link.Source.CodeKey!));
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
  /// Every link found in code with at least one end held by one of these build units or packages,
  /// in the order they were found.
  /// </summary>
  public IEnumerable<Integration> LinksTouching(IReadOnlyCollection<CodeOwner> touched)
  {
    return links.Where(link => touched.Contains(link.Source.CodeOwner!) || touched.Contains(link.Target.CodeOwner!));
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
    List<CodeKey> ancestors = new List<CodeKey>();
    CodeKey? parent = ParentOf(owner, key, grouping);
    while (parent is not null && !ancestors.Contains(parent))
    {
      ancestors.Insert(0, parent);
      parent = ParentOf(owner, parent, grouping);
    }

    return ancestors;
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
    private readonly Dictionary<CodeGrouping, ILookup<CodeKey?, CodeNode>> childrenByGrouping =
      new Dictionary<CodeGrouping, ILookup<CodeKey?, CodeNode>>();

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
      if (!childrenByGrouping.TryGetValue(grouping, out ILookup<CodeKey?, CodeNode>? children))
      {
        children = ordered
          .Where(node => BelongsTo(node.Kind, grouping))
          .ToLookup(node => node.ParentIn(grouping));

        childrenByGrouping[grouping] = children;
      }

      return children[key].ToList();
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
}
