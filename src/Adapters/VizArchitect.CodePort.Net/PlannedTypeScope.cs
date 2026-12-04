namespace VizArchitect.CodePort.Net;

/// <summary>
/// Where a planned member's parameter and return type names are looked up: the types the system
/// already has, then the namespace of the type holding the member.
/// </summary>
/// <param name="NamespaceName">The namespace of the type holding the member, or null.</param>
/// <param name="KnownTypes">The types the system already has, written or planned.</param>
internal sealed record PlannedTypeScope(string? NamespaceName, KnownTypeNames KnownTypes);
