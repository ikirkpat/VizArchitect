using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning;

/// <summary>
/// An item's statuses under a plan, and the problem with its change if the change no longer lines
/// up.
/// </summary>
public sealed record PlanStatusSet
{
  /// <summary>
  /// Creates the set; the statuses are kept in <see cref="PlanStatus"/> order, once each.
  /// </summary>
  public PlanStatusSet(IEnumerable<PlanStatus> statuses, string? problem)
  {
    Statuses = statuses.Distinct().Order().ToList();
    Problem = problem;
  }

  /// <summary>
  /// An item the plan doesn't touch.
  /// </summary>
  public static PlanStatusSet Unchanged { get; } = new PlanStatusSet(new[] { PlanStatus.Unchanged }, null);

  /// <summary>
  /// The statuses, at least one.
  /// </summary>
  public IReadOnlyList<PlanStatus> Statuses { get; }

  /// <summary>
  /// Why the item's change no longer lines up, or null.
  /// </summary>
  public string? Problem { get; }

  /// <summary>
  /// The statuses of a line made of several links: new if every changed link is new, removed if
  /// every changed link is removed, modified for any other mix, and unchanged when no link changed.
  /// The first problem among them is kept.
  /// </summary>
  public static PlanStatusSet Combine(IEnumerable<PlanStatusSet> parts)
  {
    List<PlanStatusSet> all = parts.ToList();
    string? problem = all.Select(part => part.Problem).FirstOrDefault(text => text is not null);
    List<PlanStatusSet> changed = all.Where(part => !part.Has(PlanStatus.Unchanged)).ToList();
    if (changed.Count == 0)
    {
      return Unchanged.WithProblem(problem);
    }

    PlanStatus combined = PlanStatus.Modified;
    if (changed.All(part => part.Has(PlanStatus.New)))
    {
      combined = PlanStatus.New;
    }
    else if (changed.All(part => part.Has(PlanStatus.Removed)))
    {
      combined = PlanStatus.Removed;
    }

    return new PlanStatusSet(new[] { combined }, problem);
  }

  /// <summary>
  /// The same statuses with a problem.
  /// </summary>
  public PlanStatusSet WithProblem(string? problem) => new PlanStatusSet(Statuses, problem);

  /// <summary>
  /// Whether it has this status.
  /// </summary>
  public bool Has(PlanStatus status) => Statuses.Contains(status);
}
