using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems.Integrations;

/// <summary>
/// How two parts of a system work together, such as "package reference". It lists the source
/// point → target point pairs it connects, where its links come from, and the pattern its links
/// roll up into when their ends are hidden inside closed boxes.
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
  /// <param name="origin">Whether its links are made, or only appear when other links roll up.</param>
  /// <param name="doesNeedCodeEnd">Whether a line of it needs at least one end that's a code item.</param>
  /// <param name="rollsUpInto">The pattern its links roll up into, or null for none.</param>
  public IntegrationPattern(
    ItemId id,
    string name,
    IReadOnlyList<IntegrationPair> pairs,
    bool doesBlockLoops,
    ArrowHeadStyle arrowHead,
    PatternOrigin origin,
    bool doesNeedCodeEnd,
    ItemId? rollsUpInto)
  {
    Id = id;
    Name = name;
    Pairs = pairs;
    DoesBlockLoops = doesBlockLoops;
    ArrowHead = arrowHead;
    Origin = origin;
    DoesNeedCodeEnd = doesNeedCodeEnd;
    RollsUpInto = rollsUpInto;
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

  /// <summary>
  /// Whether its links are made (by hand, or found in code), or never made and only drawn when
  /// links of other patterns roll up into it.
  /// </summary>
  public PatternOrigin Origin { get; }

  /// <summary>
  /// Whether a line of it needs at least one end that's a code item (a namespace, code folder,
  /// code file, type or member), even where its points would join two other items.
  /// </summary>
  public bool DoesNeedCodeEnd { get; }

  /// <summary>
  /// The pattern its links roll up into when their ends are hidden inside closed boxes, or null
  /// when they roll up into a plain line with no pattern.
  /// </summary>
  public ItemId? RollsUpInto { get; }

  /// <summary>Whether it connects this source point to this target point.</summary>
  public bool HasPair(ItemId sourcePointId, ItemId targetPointId)
  {
    IntegrationPair pair = new IntegrationPair(sourcePointId, targetPointId);
    return Pairs.Contains(pair);
  }
}
