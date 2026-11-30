using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// Counts links into lines: one line per pair of shown boxes, pattern, and whether the links were
/// rolled up, in the order first seen. Each line also counts its links per pattern, in the order
/// first seen. Saved links between build units get a line each, and rolled-up links of the same
/// boxes, direction and pattern join it, on every such saved line.
/// </summary>
internal sealed class LineTally
{
  private readonly Dictionary<LineKey, LineCounts> lines = new Dictionary<LineKey, LineCounts>();
  private readonly List<LineKey> order = new List<LineKey>();
  private readonly List<SavedLine> savedLines = new List<SavedLine>();

  /// <summary>
  /// Counts one more link between these boxes on the line for <paramref name="linePatternId"/>
  /// (null for a plain rolled-up line), under <paramref name="stepPatternId"/> (the pattern just
  /// below the line's on the link's roll-up chain, or the link's own) and, under that, the link's own
  /// pattern. A line with any link whose far end isn't found carries that link's mismatch.
  /// </summary>
  public void Add(
    CodeBoxKey from,
    CodeBoxKey to,
    ItemId? linePatternId,
    bool isRollUp,
    ItemId stepPatternId,
    ItemId linkPatternId,
    CodeMismatch? mismatch)
  {
    LineKey key = new LineKey(from, to, linePatternId, isRollUp);
    if (!lines.TryGetValue(key, out LineCounts? counts))
    {
      counts = new LineCounts();
      lines[key] = counts;
      order.Add(key);
    }

    counts.Add(stepPatternId, linkPatternId, mismatch);
  }

  /// <summary>
  /// Adds a line for a saved link between these two boxes, the build units it joins.
  /// </summary>
  public void AddSaved(CodeBoxKey from, CodeBoxKey to, Integration link)
  {
    savedLines.Add(new SavedLine(from, to, link));
  }

  /// <summary>
  /// Every line, with its count and its count per pattern: the code lines in the order first seen,
  /// each rolled-up one that meets saved links given once per saved link instead, then the saved
  /// links nothing rolled up into.
  /// </summary>
  public IReadOnlyList<CodeMapLine> All()
  {
    List<CodeMapLine> all = new List<CodeMapLine>();
    foreach (LineKey key in order)
    {
      all.AddRange(LinesFor(key));
    }

    IEnumerable<CodeMapLine> savedOnly = savedLines
      .Where(saved => !lines.ContainsKey(RolledUpKeyOf(saved)))
      .Select(SavedOnlyLine);

    all.AddRange(savedOnly);
    return all;
  }

  // A code line, or, for a rolled-up line that saved links share, one line per saved link.
  private IEnumerable<CodeMapLine> LinesFor(LineKey key)
  {
    CodeMapLine line = lines[key].ToLine(key);
    List<SavedLine> sharing = savedLines.Where(saved => RolledUpKeyOf(saved) == key).ToList();
    if (sharing.Count == 0)
    {
      return new[] { line with { IsMissingReference = IsMissingReference(key) } };
    }

    return sharing.Select(saved => line with { SavedLink = saved.Link });
  }

  private static CodeMapLine SavedOnlyLine(SavedLine saved)
  {
    int count = 1;
    return new CodeMapLine(saved.From, saved.To, saved.Link.PatternId, false, count, null, Array.Empty<CodePatternCount>(), saved.Link);
  }

  private static LineKey RolledUpKeyOf(SavedLine saved)
  {
    return new LineKey(saved.From, saved.To, saved.Link.PatternId, true);
  }

  // A rolled-up line of a pattern links are made of, between two build units, that no saved link
  // shares: the code uses a build unit nothing says it references.
  private static bool IsMissingReference(LineKey key)
  {
    if (!key.IsRollUp || key.PatternId is null)
    {
      return false;
    }

    bool isBetweenBuildUnits = IsBuildUnitBox(key.From) && IsBuildUnitBox(key.To);
    PatternOrigin origin = IntegrationCatalog.BuiltIn.Pattern(key.PatternId).Origin;
    return isBetweenBuildUnits && origin == PatternOrigin.Explicit;
  }

  private static bool IsBuildUnitBox(CodeBoxKey box) => box.Key is null && box.Owner.IsBuildUnit;

  private sealed record SavedLine(CodeBoxKey From, CodeBoxKey To, Integration Link);

  private sealed record LineKey(CodeBoxKey From, CodeBoxKey To, ItemId? PatternId, bool IsRollUp);

  private sealed class LineCounts
  {
    private readonly PatternTally steps = new PatternTally();
    private readonly Dictionary<ItemId, PatternTally> ownPatternsUnder = new Dictionary<ItemId, PatternTally>();
    private int total;
    private CodeMismatch? mismatch;

    public void Add(ItemId stepPatternId, ItemId linkPatternId, CodeMismatch? linkMismatch)
    {
      total++;
      mismatch ??= linkMismatch;
      steps.Add(stepPatternId);
      if (!ownPatternsUnder.TryGetValue(stepPatternId, out PatternTally? ownPatterns))
      {
        ownPatterns = new PatternTally();
        ownPatternsUnder[stepPatternId] = ownPatterns;
      }

      ownPatterns.Add(linkPatternId);
    }

    public CodeMapLine ToLine(LineKey key)
    {
      List<CodePatternCount> breakdown = steps.Counts()
        .Select(step => step with { Parts = PartsUnder(step.PatternId) })
        .ToList();

      return new CodeMapLine(key.From, key.To, key.PatternId, key.IsRollUp, total, mismatch, breakdown);
    }

    // The links' own patterns under a step, or none when the step is their own pattern.
    private IReadOnlyList<CodePatternCount> PartsUnder(ItemId stepPatternId)
    {
      List<CodePatternCount> parts = ownPatternsUnder[stepPatternId].Counts();
      bool isOwnPattern = parts.Count == 1 && parts[0].PatternId == stepPatternId;
      if (isOwnPattern)
      {
        return Array.Empty<CodePatternCount>();
      }

      return parts;
    }
  }

  // How many times each pattern was counted, in the order first seen.
  private sealed class PatternTally
  {
    private readonly Dictionary<ItemId, int> perPattern = new Dictionary<ItemId, int>();
    private readonly List<ItemId> patternOrder = new List<ItemId>();

    public void Add(ItemId patternId)
    {
      if (perPattern.TryGetValue(patternId, out int count))
      {
        perPattern[patternId] = count + 1;
        return;
      }

      perPattern[patternId] = 1;
      patternOrder.Add(patternId);
    }

    public List<CodePatternCount> Counts()
    {
      return patternOrder
        .Select(patternId => new CodePatternCount(patternId, perPattern[patternId]))
        .ToList();
    }
  }
}
