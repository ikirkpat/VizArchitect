namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// The area a region needs while its size is being worked out. It starts as a low guess, and is raised each
/// time that turns out too small.
/// </summary>
public sealed class AreaNeeds
{
  private readonly IReadOnlyList<AreaNeeds> divisions;
  private double least;

  /// <param name="own">A low guess for its name, nodes and free nested regions.</param>
  /// <param name="divisions">What its sub-regions need.</param>
  public AreaNeeds(double own, IReadOnlyList<AreaNeeds> divisions)
  {
    Own = own;
    this.divisions = divisions;
  }

  /// <summary>What its name, nodes and free nested regions need.</summary>
  public double Own { get; private set; }

  /// <summary>What it needs in all.</summary>
  public double Total => Math.Max(least, Own + divisions.Sum(division => division.Total));

  /// <summary>Notes that it needs at least this much in all.</summary>
  public void Raise(double area) => least = Math.Max(least, area);

  /// <summary>Notes that its name, nodes and free nested regions need at least this much.</summary>
  public void RaiseOwn(double area) => Own = Math.Max(Own, area);
}
