using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One line on a map level: an arrow from its source box to its target box, labeled with its
/// pattern's name. It shows one hand-made link, or, on code levels, every link of one pattern
/// between two boxes rolled up, with their count.
/// </summary>
public sealed class MapLineViewModel
{
  /// <summary>
  /// Creates a line.
  /// </summary>
  /// <param name="link">The link it shows, or null for links found in code, rolled up.</param>
  /// <param name="sourceKey">The key of the box the arrow starts at.</param>
  /// <param name="targetKey">The key of the box the arrow points at.</param>
  /// <param name="label">The text shown on the line: the links' pattern name.</param>
  /// <param name="count">How many links it stands for.</param>
  /// <param name="mismatch">Set when a far end isn't in the other build unit's code now.</param>
  /// <param name="arrowHead">How the arrowhead at its target end is drawn.</param>
  /// <param name="isRollUp">Whether it rolls up links of any pattern from inside closed boxes, drawn without a label.</param>
  /// <param name="breakdown">How many of its links follow each pattern; empty for a hand-made link.</param>
  public MapLineViewModel(
    IntegrationRef? link,
    string sourceKey,
    string targetKey,
    string label,
    int count = 1,
    MismatchDto? mismatch = null,
    ArrowHeadStyle arrowHead = ArrowHeadStyle.Open,
    bool isRollUp = false,
    IReadOnlyList<PatternCountDto>? breakdown = null)
  {
    Link = link;
    SourceKey = sourceKey;
    TargetKey = targetKey;
    Label = label;
    Count = count;
    Mismatch = mismatch;
    ArrowHead = arrowHead;
    IsRollUp = isRollUp;
    Breakdown = breakdown ?? Array.Empty<PatternCountDto>();
  }

  /// <summary>The hand-made link the line shows, or null for links found in code.</summary>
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
  /// Whether it rolls up links of any pattern whose ends are inside closed boxes: a plain arrow
  /// with no label or count, and an empty <see cref="Label"/>.
  /// </summary>
  public bool IsRollUp { get; }

  /// <summary>How many of its links follow each pattern, in the order Core found them.</summary>
  public IReadOnlyList<PatternCountDto> Breakdown { get; }

  /// <summary>Whether it's the same line as another: the same link, or the same boxes and pattern.</summary>
  public bool IsSameLineAs(MapLineViewModel other)
  {
    return Link == other.Link && SourceKey == other.SourceKey && TargetKey == other.TargetKey && Label == other.Label;
  }
}
