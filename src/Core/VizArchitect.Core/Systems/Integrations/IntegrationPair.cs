using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems.Integrations;

/// <summary>
/// One source point → target point pair a pattern connects.
/// </summary>
/// <param name="SourcePointId">The source integration point's ID.</param>
/// <param name="TargetPointId">The target integration point's ID.</param>
public sealed record IntegrationPair(ItemId SourcePointId, ItemId TargetPointId);
