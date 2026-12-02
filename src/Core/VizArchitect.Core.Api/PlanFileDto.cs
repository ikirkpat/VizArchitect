using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// What a plan file says about where it belongs, so a front end can open its system and then the
/// plan.
/// </summary>
/// <param name="SystemFilePath">The full path of the system file the plan belongs to.</param>
/// <param name="PlanId">The ID of the plan the file holds.</param>
public sealed record PlanFileDto(string SystemFilePath, ItemId PlanId);
