using VizArchitect.Domain.Common;

namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// Counts links into lines: one line per pair of shown boxes and pattern, in the order first seen.
/// </summary>
internal sealed class LineTally
{
  private readonly Dictionary<LineKey, int> counts = new Dictionary<LineKey, int>();
  private readonly Dictionary<LineKey, CodeMismatch> mismatches = new Dictionary<LineKey, CodeMismatch>();
  private readonly List<LineKey> order = new List<LineKey>();

  /// <summary>
  /// Counts one more link of this pattern between these boxes. A line with any link whose far end
  /// isn't found carries that link's mismatch.
  /// </summary>
  public void Add(CodeBoxKey from, CodeBoxKey to, ItemId patternId, CodeMismatch? mismatch)
  {
    LineKey key = new LineKey(from, to, patternId);
    if (mismatch is not null)
    {
      mismatches.TryAdd(key, mismatch);
    }

    if (counts.TryGetValue(key, out int count))
    {
      counts[key] = count + 1;
      return;
    }

    counts[key] = 1;
    order.Add(key);
  }

  /// <summary>Every line, with its count.</summary>
  public IReadOnlyList<CodeMapLine> All()
  {
    return order
      .Select(key => new CodeMapLine(key.From, key.To, key.PatternId, counts[key], mismatches.GetValueOrDefault(key)))
      .ToList();
  }

  private sealed record LineKey(CodeBoxKey From, CodeBoxKey To, ItemId PatternId);
}
