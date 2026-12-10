using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// The places one owner offers a code item being moved, indexed once so each of its nodes can be
/// judged quickly: whether the parent is there, the kind fits it, it isn't the item or inside it,
/// no item of the same kind there has its name, and (in another owner) no node has the key of
/// anything that moves.
/// </summary>
internal sealed class CodeMovePlaces
{
  private readonly CodeNode node;
  private readonly bool isSameOwner;
  private readonly IReadOnlySet<CodeKey> subtree;
  private readonly Dictionary<CodeKey, CodeNode> toNodes;
  private readonly HashSet<(CodeKey? Parent, string Name)> namespaceNames;
  private readonly HashSet<(CodeKey? Parent, string Name)> folderNames;
  private readonly CodeKey? takenKey;

  /// <summary>
  /// Indexes the places an owner offers.
  /// </summary>
  /// <param name="node">The item being moved.</param>
  /// <param name="isSameOwner">Whether the owner is the item's own.</param>
  /// <param name="subtree">The keys of the item and everything inside it.</param>
  /// <param name="toNodes">The owner's nodes.</param>
  public CodeMovePlaces(CodeNode node, bool isSameOwner, IReadOnlySet<CodeKey> subtree, IReadOnlyList<CodeNode> toNodes)
  {
    this.node = node;
    this.isSameOwner = isSameOwner;
    this.subtree = subtree;
    this.toNodes = toNodes.ToDictionary(candidate => candidate.Key);

    List<CodeNode> sameKind = toNodes.Where(candidate => candidate.Kind == node.Kind && candidate.Key != node.Key).ToList();
    namespaceNames = sameKind.Select(candidate => (candidate.NamespaceParent, candidate.Name)).ToHashSet();
    folderNames = sameKind.Select(candidate => (candidate.FolderParent, candidate.Name)).ToHashSet();
    takenKey = isSameOwner ? null : toNodes.FirstOrDefault(candidate => subtree.Contains(candidate.Key))?.Key;
  }

  /// <summary>
  /// Why the item can't go in this parent of the owner, or at its top; null when these rules allow it.
  /// </summary>
  public string? RefusalFor(CodeKey? toParent)
  {
    CodeNode? parent = null;
    if (toParent is not null && !toNodes.TryGetValue(toParent, out parent))
    {
      return string.Format(SoftwareSystem.NoCodeParentReasonFormat, toParent);
    }

    string? kindRefusal = SoftwareSystem.KindRefusalOf(node.Kind, parent);
    if (kindRefusal is not null)
    {
      return kindRefusal;
    }

    if (isSameOwner && parent is not null && subtree.Contains(parent.Key))
    {
      return SoftwareSystem.MoveInsideItselfReason;
    }

    if (IsNameTaken(parent))
    {
      return string.Format(SoftwareSystem.SameNameTakenReasonFormat, SoftwareSystem.KindName(node.Kind), node.Name);
    }

    if (takenKey is not null)
    {
      return string.Format(SoftwareSystem.CodeKeyTakenReasonFormat, takenKey);
    }

    return null;
  }

  // Whether an item of its kind with its name sits right there, in the grouping it would sit in.
  private bool IsNameTaken(CodeNode? parent)
  {
    bool isByFolder = parent is null
      ? node.Kind is CodeNodeKind.Folder or CodeNodeKind.File
      : parent.Kind is CodeNodeKind.Folder or CodeNodeKind.File;

    (CodeKey? Parent, string Name) place = (parent?.Key, node.Name);
    return isByFolder ? folderNames.Contains(place) : namespaceNames.Contains(place);
  }
}
