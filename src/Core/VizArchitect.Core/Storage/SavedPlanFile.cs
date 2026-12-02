using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Storage;

/// <summary>
/// What a plan file says about where it belongs: the system file it names, and the plan it holds.
/// </summary>
/// <param name="SystemFilePath">The full path of the system file the plan names.</param>
/// <param name="PlanId">The ID of the plan the file holds.</param>
public sealed record SavedPlanFile(string SystemFilePath, ItemId PlanId);
