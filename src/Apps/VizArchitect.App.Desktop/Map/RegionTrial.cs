using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// How regions are arranged on screen while the architect drags, before anything is saved.
/// </summary>
/// <param name="Arrangements">The arrangements to use instead of the saved ones, by box key.</param>
/// <param name="Order">The box keys of a region's sub-regions in the order to try; null to keep it.</param>
public sealed record RegionTrial(IReadOnlyDictionary<string, RegionArrangementDto> Arrangements, IReadOnlyList<string>? Order = null)
{
  /// <summary>The keys of every region the trial changes.</summary>
  public IEnumerable<string> Keys => Arrangements.Keys.Concat(Order ?? Array.Empty<string>());
}
