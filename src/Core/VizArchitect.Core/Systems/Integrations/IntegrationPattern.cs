using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems.Integrations;

/// <summary>
/// How two parts of a system work together, such as "package reference". It lists the source
/// point → target point pairs it connects.
/// </summary>
public sealed class IntegrationPattern
{
  /// <summary>
  /// Creates a pattern.
  /// </summary>
  /// <param name="id">Its ID, which saved links refer to.</param>
  /// <param name="name">The name the user sees, also the label on its links.</param>
  /// <param name="pairs">The pairs it connects.</param>
  /// <param name="doesBlockLoops">Whether its links may not lead back to their source.</param>
  /// <param name="arrowHead">How the arrowhead on its lines is drawn.</param>
  public IntegrationPattern(
    ItemId id,
    string name,
    IReadOnlyList<IntegrationPair> pairs,
    bool doesBlockLoops,
    ArrowHeadStyle arrowHead)
  {
    Id = id;
    Name = name;
    Pairs = pairs;
    DoesBlockLoops = doesBlockLoops;
    ArrowHead = arrowHead;
  }

  /// <summary>Its ID, which saved links refer to.</summary>
  public ItemId Id { get; }

  /// <summary>The name the user sees, also the label on its links.</summary>
  public string Name { get; }

  /// <summary>The source point → target point pairs it connects.</summary>
  public IReadOnlyList<IntegrationPair> Pairs { get; }

  /// <summary>Whether its links may not lead back to their source.</summary>
  public bool DoesBlockLoops { get; }

  /// <summary>How the arrowhead on its lines is drawn.</summary>
  public ArrowHeadStyle ArrowHead { get; }

  /// <summary>Whether it connects this source point to this target point.</summary>
  public bool HasPair(ItemId sourcePointId, ItemId targetPointId)
  {
    IntegrationPair pair = new IntegrationPair(sourcePointId, targetPointId);
    return Pairs.Contains(pair);
  }
}
