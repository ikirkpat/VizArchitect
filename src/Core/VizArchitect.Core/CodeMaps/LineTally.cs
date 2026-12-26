using VizArchitect.Core.Planning;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// Counts links into lines: one line per pair of shown boxes, pattern, and whether the links were
/// rolled up, in the order first seen. Each line also counts its links per pattern, in the order
/// first seen. Saved links between build units get a line each, and rolled-up links of the same
/// boxes, direction and pattern join it, on every such saved line. Under a plan, each line says
/// whether every link it stands for is removed.
/// </summary>
internal sealed class LineTally
{
  private readonly Dictionary<LineKey, LineCounts> lines = new Dictionary<LineKey, LineCounts>();
  private readonly List<LineKey> order = new List<LineKey>();
  private readonly List<SavedLine> savedLines = new List<SavedLine>();
  private readonly Func<Integration, PlanStatusSet>? statusOfLink;
  private readonly List<CountedLink>? countedLinks;

  /// <summary>
  /// Creates an empty tally.
  /// </summary>
  /// <param name="statusOfLink">Each link's statuses under the open plan; null with no plan open.</param>
  /// <param name="keepsLinks">Whether it remembers each link it counts, for <see cref="CopyTo"/>.</param>
  public LineTally(Func<Integration, PlanStatusSet>? statusOfLink, bool keepsLinks = false)
  {
    this.statusOfLink = statusOfLink;
    countedLinks = keepsLinks ? new List<CountedLink>() : null;
  }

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
    Integration link,
    CodeMismatch? mismatch)
  {
    LineKey key = new LineKey(from, to, linePatternId, isRollUp);
    countedLinks?.Add(new CountedLink(key, stepPatternId, link, mismatch));
    if (!lines.TryGetValue(key, out LineCounts? counts))
    {
      counts = new LineCounts();
      lines[key] = counts;
      order.Add(key);
    }

    counts.Add(stepPatternId, link.PatternId, mismatch, statusOfLink?.Invoke(link));
  }

  /// <summary>
  /// Adds a line for a saved link between these two boxes, the build units it joins.
  /// </summary>
  public void AddSaved(CodeBoxKey from, CodeBoxKey to, Integration link)
  {
    savedLines.Add(new SavedLine(from, to, link));
  }

  /// <summary>
  /// Counts every link again in another tally, with some of the boxes standing in for others. A link with an
  /// end that moved to a region's box is rolled up into "depends on", and one with both ends in the same
  /// box isn't counted. Links that aren't saved ones are only copied by a tally that keeps its links.
  /// </summary>
  /// <param name="other">The tally to count them in.</param>
  /// <param name="endAt">The box a line to this box ends at: itself, or the region's box that hides it.</param>
  public void CopyTo(LineTally other, Func<CodeBoxKey, CodeBoxKey> endAt)
  {
    foreach (CountedLink counted in countedLinks ?? Enumerable.Empty<CountedLink>())
    {
      LineKey line = counted.Line;
      CodeBoxKey from = endAt(line.From);
      CodeBoxKey to = endAt(line.To);
      if (from == line.From && to == line.To)
      {
        other.Add(from, to, line.PatternId, line.IsRollUp, counted.StepPatternId, counted.Link, counted.Mismatch);
        continue;
      }

      other.AddRolledUpToRegion(from, to, counted.Link);
    }

    foreach (SavedLine saved in savedLines)
    {
      CodeBoxKey from = endAt(saved.From);
      CodeBoxKey to = endAt(saved.To);
      if (from == saved.From && to == saved.To)
      {
        other.AddSaved(from, to, saved.Link);
        continue;
      }

      other.AddRolledUpToRegion(from, to, saved.Link);
    }
  }

  private void AddRolledUpToRegion(CodeBoxKey from, CodeBoxKey to, Integration link)
  {
    if (from == to)
    {
      return;
    }

    IntegrationPattern? pattern = IntegrationCatalog.BuiltIn.RollUpFor(link.PatternId, KindAt(from, link.Source), KindAt(to, link.Target));
    ItemId step = pattern is null ? link.PatternId : IntegrationCatalog.BuiltIn.StepBelow(link.PatternId, pattern.Id);
    Add(from, to, pattern?.Id, true, step, link, null);
  }

  private static ItemKind KindAt(CodeBoxKey box, LinkEnd end) => box.Owner.IsRegion ? ItemKind.Region : end.Kind;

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
    LineCounts counts = lines[key];
    CodeMapLine line = counts.ToLine(key);
    List<SavedLine> sharing = savedLines.Where(saved => RolledUpKeyOf(saved) == key).ToList();
    if (sharing.Count == 0)
    {
      CodeMapLine codeLine = line with
      {
        IsMissingReference = IsMissingReference(key),
        PlanStatus = counts.Status(),
        IsWhollyRemoved = counts.IsWhollyRemoved(),
      };

      return new[] { codeLine };
    }

    return sharing.Select(saved => LineSharing(line, counts, saved));
  }

  private CodeMapLine LineSharing(CodeMapLine line, LineCounts counts, SavedLine saved)
  {
    PlanStatusSet? savedStatus = StatusOf(saved.Link);
    return line with
    {
      SavedLink = saved.Link,
      PlanStatus = counts.Status(savedStatus),
      IsWhollyRemoved = counts.IsWhollyRemoved(savedStatus),
    };
  }

  private CodeMapLine SavedOnlyLine(SavedLine saved)
  {
    int count = 1;
    CodeMapLine line = new CodeMapLine(saved.From, saved.To, saved.Link.PatternId, false, count, null, Array.Empty<CodePatternCount>(), saved.Link);
    PlanStatusSet? status = StatusOf(saved.Link);
    bool isWhollyRemoved = status is not null && status.Has(PlanStatus.Removed);
    return line with { PlanStatus = status, IsWhollyRemoved = isWhollyRemoved };
  }

  private PlanStatusSet? StatusOf(Integration link) => statusOfLink?.Invoke(link);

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

  private sealed record CountedLink(LineKey Line, ItemId StepPatternId, Integration Link, CodeMismatch? Mismatch);

  private sealed record SavedLine(CodeBoxKey From, CodeBoxKey To, Integration Link);

  private sealed record LineKey(CodeBoxKey From, CodeBoxKey To, ItemId? PatternId, bool IsRollUp);

  private sealed class LineCounts
  {
    private readonly PatternTally steps = new PatternTally();
    private readonly Dictionary<ItemId, PatternTally> ownPatternsUnder = new Dictionary<ItemId, PatternTally>();
    private readonly List<PlanStatusSet> statuses = new List<PlanStatusSet>();
    private int total;
    private CodeMismatch? mismatch;

    public void Add(ItemId stepPatternId, ItemId linkPatternId, CodeMismatch? linkMismatch, PlanStatusSet? status)
    {
      total++;
      if (status is not null)
      {
        statuses.Add(status);
      }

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

    // The line's statuses from its links' and any saved link's; null with no plan open.
    public PlanStatusSet? Status(PlanStatusSet? savedLinkStatus = null)
    {
      IEnumerable<PlanStatusSet> parts = statuses;
      if (savedLinkStatus is not null)
      {
        parts = parts.Append(savedLinkStatus);
      }

      List<PlanStatusSet> all = parts.ToList();
      return all.Count == 0 ? null : PlanStatusSet.Combine(all);
    }

    // Whether every link's statuses, and any saved link's, have Removed; false with no plan open.
    public bool IsWhollyRemoved(PlanStatusSet? savedLinkStatus = null)
    {
      if (statuses.Count == 0)
      {
        return false;
      }

      bool isEveryLinkRemoved = statuses.All(status => status.Has(PlanStatus.Removed));
      bool isSavedLinkKept = savedLinkStatus is not null && !savedLinkStatus.Has(PlanStatus.Removed);
      return isEveryLinkRemoved && !isSavedLinkKept;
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
