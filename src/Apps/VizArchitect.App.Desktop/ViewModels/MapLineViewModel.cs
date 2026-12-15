using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One line on a map level: an arrow from its source box to its target box, labeled with its
/// pattern's name. It shows one hand-made link, or, on code levels, the links of one pattern
/// between two boxes, or the links rolled up into one pattern between them, with their count. On a
/// method flow level, it joins a node to the next one down its branch, labeled with the branch,
/// or an arrow back to a member further up.
/// </summary>
public sealed class MapLineViewModel
{
  /// <summary>
  /// Creates a line.
  /// </summary>
  /// <param name="link">The hand-made or saved link it shows, or null for a line of code links only.</param>
  /// <param name="sourceKey">The key of the box the arrow starts at.</param>
  /// <param name="targetKey">The key of the box the arrow points at.</param>
  /// <param name="label">The text shown on the line: the links' pattern name.</param>
  /// <param name="count">How many links it stands for.</param>
  /// <param name="mismatch">Set when a far end isn't in the other build unit's code now.</param>
  /// <param name="arrowHead">How the arrowhead at its target end is drawn.</param>
  /// <param name="isRollUp">Whether it holds links rolled up from inside closed boxes, so Show Breakdown applies.</param>
  /// <param name="breakdown">How many of its links follow each pattern; empty for a hand-made link.</param>
  /// <param name="isMissingReference">Whether it's a rolled-up line between two build units that no saved link joins.</param>
  /// <param name="linkPoints">The names of the points its saved link joins, when it has one.</param>
  /// <param name="planStatus">Its statuses under the open plan; null with no plan open.</param>
  /// <param name="isArrowBack">Whether it's a method flow's arrow back to a member already further up its path.</param>
  /// <param name="isWhollyRemoved">Whether the open plan removes every link it stands for.</param>
  public MapLineViewModel(
    IntegrationRef? link,
    string sourceKey,
    string targetKey,
    string label,
    int count = 1,
    MismatchDto? mismatch = null,
    ArrowHeadStyle arrowHead = ArrowHeadStyle.Open,
    bool isRollUp = false,
    IReadOnlyList<PatternCountDto>? breakdown = null,
    bool isMissingReference = false,
    LinkPointNamesDto? linkPoints = null,
    PlanStatusDto? planStatus = null,
    bool isArrowBack = false,
    bool isWhollyRemoved = false)
  {
    PlanStatus = planStatus;
    IsArrowBack = isArrowBack;
    IsWhollyRemoved = isWhollyRemoved;
    Link = link;
    SourceKey = sourceKey;
    TargetKey = targetKey;
    Label = label;
    Count = count;
    Mismatch = mismatch;
    ArrowHead = arrowHead;
    IsRollUp = isRollUp;
    Breakdown = breakdown ?? Array.Empty<PatternCountDto>();
    IsMissingReference = isMissingReference;
    LinkPoints = linkPoints;
  }

  /// <summary>Its statuses under the open plan; null with no plan open.</summary>
  public PlanStatusDto? PlanStatus { get; }

  /// <summary>
  /// Whether the open plan removes every link it stands for, so Show Removed hides it while it's
  /// off. A line still carrying a link the plan keeps is marked removed but not wholly removed.
  /// </summary>
  public bool IsWhollyRemoved { get; }

  /// <summary>Whether it's a method flow's arrow back to a member already further up its path.</summary>
  public bool IsArrowBack { get; }

  /// <summary>How the map colors it under the open plan.</summary>
  public PlanLook PlanLook => PlanLooks.Of(PlanStatus);

  /// <summary>Why the open plan's change to it no longer lines up; null when it does.</summary>
  public string? PlanProblem => PlanStatus?.Problem;

  /// <summary>The hand-made or saved link the line shows, or null for a line of code links only.</summary>
  public IntegrationRef? Link { get; }

  /// <summary>The key of the box the arrow starts at.</summary>
  public string SourceKey { get; }

  /// <summary>The key of the box the arrow points at.</summary>
  public string TargetKey { get; }

  /// <summary>The text shown on the line: the links' pattern name.</summary>
  public string Label { get; }

  /// <summary>How many links the line stands for.</summary>
  public int Count { get; }

  /// <summary>Set when a far end isn't in the other build unit's code now; drawn with a warning.</summary>
  public MismatchDto? Mismatch { get; }

  /// <summary>How the arrowhead at its target end is drawn: a hollow triangle for inheriting and implementing.</summary>
  public ArrowHeadStyle ArrowHead { get; }

  /// <summary>
  /// Whether it holds links rolled up from inside closed boxes. It's labeled with the pattern they
  /// roll up into, or, when no pattern can join its boxes, drawn plain with an empty
  /// <see cref="Label"/>.
  /// </summary>
  public bool IsRollUp { get; }

  /// <summary>How many of its links follow each pattern, in the order Core found them.</summary>
  public IReadOnlyList<PatternCountDto> Breakdown { get; }

  /// <summary>
  /// Whether it's a rolled-up line between two build units that no saved link joins: the code uses
  /// a build unit nothing says it references. Drawn with a warning.
  /// </summary>
  public bool IsMissingReference { get; }

  /// <summary>The names of the points its saved link joins, when it has one; null otherwise.</summary>
  public LinkPointNamesDto? LinkPoints { get; }

  /// <summary>
  /// Whether it's drawn with a warning marker: it's mismatched, misses a reference, or its change in
  /// the open plan no longer lines up.
  /// </summary>
  public bool HasWarning => Mismatch is not null || IsMissingReference || PlanProblem is not null;

  /// <summary>
  /// Whether it's the same line as another: the same link, boxes and pattern, and both rolled up or
  /// both not.
  /// </summary>
  public bool IsSameLineAs(MapLineViewModel other)
  {
    bool isSameEnds = SourceKey == other.SourceKey && TargetKey == other.TargetKey;
    return Link == other.Link && isSameEnds && Label == other.Label && IsRollUp == other.IsRollUp;
  }
}
