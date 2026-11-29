using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// One public node found in a build unit's or external package's code: a namespace, folder, file,
/// type or member. It has two parents, one per grouping, so the map can show it by namespace or by
/// folder.
/// </summary>
public sealed class CodeNode
{
  /// <summary>
  /// Creates a code node.
  /// </summary>
  /// <param name="key">Its key, unique within its build unit or package.</param>
  /// <param name="kind">Its language-neutral kind.</param>
  /// <param name="kindLabel">The label the language adapter gives its kind, such as «record».</param>
  /// <param name="name">The name the user sees.</param>
  /// <param name="namespaceParent">The node holding it when grouped by namespace, or null at the top.</param>
  /// <param name="folderParent">The node holding it when grouped by folder, or null at the top.</param>
  public CodeNode(
    CodeKey key,
    CodeNodeKind kind,
    string kindLabel,
    string name,
    CodeKey? namespaceParent,
    CodeKey? folderParent)
  {
    Key = key;
    Kind = kind;
    KindLabel = kindLabel;
    Name = name;
    NamespaceParent = namespaceParent;
    FolderParent = folderParent;
  }

  /// <summary>Its key, unique within its build unit or package.</summary>
  public CodeKey Key { get; }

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
