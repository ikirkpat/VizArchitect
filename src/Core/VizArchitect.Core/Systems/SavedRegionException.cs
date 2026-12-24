using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// A saved region that breaks a rule. It names the region, so whoever reads its file can say which one
/// is at fault.
/// </summary>
public sealed class SavedRegionException : DomainRuleException
{
  /// <summary>
  /// Creates the error for a saved region.
  /// </summary>
  /// <param name="regionId">The region's ID.</param>
  /// <param name="message">What's wrong, for the user.</param>
  public SavedRegionException(ItemId regionId, string message)
    : base(message)
  {
    RegionId = regionId;
  }

  /// <summary>The ID of the region that breaks the rule.</summary>
  public ItemId RegionId { get; }
}
