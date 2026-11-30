using VizArchitect.Domain.Common;

namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// Counts links into lines: one line per pair of shown boxes and pattern, in the order first seen.
/// Rolled-up links have no pattern, so every rolled-up link between two boxes shares one line.
/// Each line also counts its links per pattern, in the order first seen.
/// </summary>
internal sealed class LineTally
{
  private readonly Dictionary<LineKey, LineCounts> lines = new Dictionary<LineKey, LineCounts>();
  private readonly List<LineKey> order = new List<LineKey>();

  /// <summary>
  /// Counts one more link between these boxes on the line for <paramref name="linePatternId"/>
  /// (null for the rolled-up line), under the link's own pattern. A line with any link whose far
  /// end isn't found carries that link's mismatch.
  /// </summary>
  public void Add(CodeBoxKey from, CodeBoxKey to, ItemId? linePatternId, ItemId linkPatternId, CodeMismatch? mismatch)
  {
    LineKey key = new LineKey(from, to, linePatternId);
    if (!lines.TryGetValue(key, out LineCounts? counts))
    {
      counts = new LineCounts();
      lines[key] = counts;
      order.Add(key);
    }

    counts.Add(linkPatternId, mismatch);
  }

  /// <summary>Every line, with its count and its count per pattern.</summary>
  public IReadOnlyList<CodeMapLine> All()
  {
    return order
      .Select(key => lines[key].ToLine(key))
      .ToList();
  }

  private sealed record LineKey(CodeBoxKey From, CodeBoxKey To, ItemId? PatternId);

  private sealed class LineCounts
  {
    private readonly Dictionary<ItemId, int> perPattern = new Dictionary<ItemId, int>();
    private readonly List<ItemId> patternOrder = new List<ItemId>();
    private int total;
    private CodeMismatch? mismatch;

    public void Add(ItemId patternId, CodeMismatch? linkMismatch)
    {
      total++;
      mismatch ??= linkMismatch;
      if (perPattern.TryGetValue(patternId, out int count))
      {
        perPattern[patternId] = count + 1;
        return;
      }

      perPattern[patternId] = 1;
      patternOrder.Add(patternId);
    }

    public CodeMapLine ToLine(LineKey key)
    {
      List<CodePatternCount> breakdown = patternOrder
        .Select(patternId => new CodePatternCount(patternId, perPattern[patternId]))
        .ToList();

      return new CodeMapLine(key.From, key.To, key.PatternId, total, mismatch, breakdown);
    }
  }
}
