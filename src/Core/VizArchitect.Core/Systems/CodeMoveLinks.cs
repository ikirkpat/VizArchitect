using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// What a code item's move takes along: the keys of the item and everything inside it, and every
/// code link into or out of them, found once per item.
/// </summary>
/// <param name="Subtree">The keys of the item and everything inside it, in either grouping.</param>
/// <param name="Links">The code links with an end in the subtree.</param>
public sealed record CodeMoveLinks(IReadOnlySet<CodeKey> Subtree, IReadOnlyList<CodeMoveLink> Links)
{
  /// <summary>
  /// What moving this item of this owner takes along, in one pass over the system's links.
  /// </summary>
  public static CodeMoveLinks Of(SoftwareSystem system, CodeOwner owner, CodeKey key)
  {
    IReadOnlySet<CodeKey> subtree = system.SubtreeOf(owner, key);
    List<CodeMoveLink> links = new List<CodeMoveLink>();
    foreach (Integration link in system.AllLinks())
    {
      bool isSourceInside = IsInside(link.Source, owner, subtree);
      bool isTargetInside = IsInside(link.Target, owner, subtree);
      if (isSourceInside || isTargetInside)
      {
        links.Add(new CodeMoveLink(link, isSourceInside, isTargetInside));
      }
    }

    return new CodeMoveLinks(subtree, links);
  }

  private static bool IsInside(LinkEnd end, CodeOwner owner, IReadOnlySet<CodeKey> subtree)
  {
    return end.IsCode && end.CodeOwner == owner && subtree.Contains(end.CodeKey!);
  }
}
