using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// The pastel colors offered for regions, and the pick for a new region that's given no color.
/// </summary>
public sealed class RegionPastelPicker
{
  private static readonly string[] PastelTexts =
  {
    "#F4A6A6", // red
    "#F7C59F", // orange
    "#F6E3A1", // yellow
    "#CFE8A9", // lime
    "#A8DDB5", // green
    "#A3DED6", // teal
    "#A6D8F0", // sky blue
    "#AEC6F6", // blue
    "#C5B8F0", // violet
    "#E3B5E8", // purple
    "#F5B5D2", // pink
    "#D8C3A5", // tan
  };

  private readonly Func<int, int> randomIndex;

  /// <summary>
  /// Creates a picker.
  /// </summary>
  /// <param name="randomIndex">Gives a random number from 0 to just below the one it's given.</param>
  public RegionPastelPicker(Func<int, int> randomIndex)
  {
    this.randomIndex = randomIndex;
  }

  /// <summary>The pastel colors, in the order they're offered.</summary>
  public static IReadOnlyList<RegionColor> Pastels { get; } = PastelTexts.Select(RegionColor.Parse).ToList();

  /// <summary>
  /// A random pastel that isn't used yet, or any random pastel when they all are.
  /// </summary>
  /// <param name="used">The colors already used.</param>
  public RegionColor PickFor(IEnumerable<RegionColor> used)
  {
    List<RegionColor> unused = Pastels.Except(used).ToList();
    IReadOnlyList<RegionColor> choices = unused.Count > 0 ? unused : Pastels;

    return choices[randomIndex(choices.Count)];
  }
}
