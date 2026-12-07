using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// What a plan file says about where it belongs, so a front end can open its system and then the
/// plan, or say which system it was made from when that system isn't there.
/// </summary>
/// <param name="SystemFilePath">The full path of the system file the plan names.</param>
/// <param name="PlanId">The ID of the plan the file holds.</param>
/// <param name="Title">The plan's title.</param>
/// <param name="IsSystemFileFound">Whether the system file the plan names is there.</param>
public sealed record PlanFileDto(string SystemFilePath, ItemId PlanId, string Title, bool IsSystemFileFound);
