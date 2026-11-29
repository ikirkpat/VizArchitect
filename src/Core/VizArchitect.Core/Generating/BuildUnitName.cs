using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Generating;

/// <summary>
/// The ID and name for a build unit that generating adds.
/// </summary>
/// <param name="Id">A free ID in its component.</param>
/// <param name="Name">A free name in its component.</param>
public sealed record BuildUnitName(ItemId Id, string Name);
