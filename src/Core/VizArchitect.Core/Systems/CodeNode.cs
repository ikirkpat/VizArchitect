using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// One public node found in a build unit's or external package's code: a namespace, folder, file,
/// type or member. It has two parents, one per grouping, so the map can show it by namespace or by
/// folder.
/// </summary>
public sealed class CodeNode
{
  private static readonly IReadOnlyDictionary<string, string> NoDetails = new Dictionary<string, string>();

  /// <summary>
  /// Creates a code node.
  /// </summary>
  /// <param name="key">Its key, unique within its build unit or package.</param>
  /// <param name="kind">Its language-neutral kind.</param>
  /// <param name="kindLabel">The label the language adapter gives its kind, such as «record».</param>
  /// <param name="name">The name the user sees.</param>
  /// <param name="namespaceParent">The node holding it when grouped by namespace, or null at the top.</param>
  /// <param name="folderParent">The node holding it when grouped by folder, or null at the top.</param>
  /// <param name="spot">
  /// Where it's written, for a type or member of a build unit; null for other nodes, and for ones
  /// generated before places were noted.
  /// </param>
  /// <param name="description">A plan's description of it; null for code that was read.</param>
  /// <param name="details">A plan's detail fields for it, by name; none for code that was read.</param>
  /// <param name="flow">What a member with code does, step by step; null for other nodes.</param>
  public CodeNode(
    CodeKey key,
    CodeNodeKind kind,
    string kindLabel,
    string name,
    CodeKey? namespaceParent,
    CodeKey? folderParent,
    CodeSpot? spot = null,
    string? description = null,
    IReadOnlyDictionary<string, string>? details = null,
    MethodFlow? flow = null)
  {
    Description = description;
    Details = details ?? NoDetails;
    Flow = flow;
    Key = key;
    Kind = kind;
    KindLabel = kindLabel;
    Name = name;
    NamespaceParent = namespaceParent;
    FolderParent = folderParent;
    Spot = spot;
  }

  /// <summary>Its key, unique within its build unit or package.</summary>
  public CodeKey Key { get; }

  /// <summary>A plan's description of it; null for code that was read.</summary>
  public string? Description { get; }

  /// <summary>A plan's detail fields for it, by name, such as a method's parameters; empty for code that was read.</summary>
  public IReadOnlyDictionary<string, string> Details { get; }

  /// <summary>Its language-neutral kind.</summary>
  public CodeNodeKind Kind { get; }

  /// <summary>The label the language adapter gives its kind, such as «record».</summary>
  public string KindLabel { get; }

  /// <summary>The name the user sees.</summary>
  public string Name { get; }

  /// <summary>The node holding it when grouped by namespace, or null at the top.</summary>
  public CodeKey? NamespaceParent { get; }

  /// <summary>The node holding it when grouped by folder, or null at the top.</summary>
  public CodeKey? FolderParent { get; }

  /// <summary>Where it's written, or null when that isn't known.</summary>
  public CodeSpot? Spot { get; }

  /// <summary>What a member with code does, step by step; null for other nodes.</summary>
  public MethodFlow? Flow { get; }

  /// <summary>The node holding it in this grouping, or null at the top.</summary>
  public CodeKey? ParentIn(CodeGrouping grouping)
  {
    if (grouping == CodeGrouping.Folder)
    {
      return FolderParent;
    }

    return NamespaceParent;
  }
}
