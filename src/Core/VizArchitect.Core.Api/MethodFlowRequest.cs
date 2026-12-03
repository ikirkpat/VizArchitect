namespace VizArchitect.Core.Api;

/// <summary>
/// Asks for one member's method flow.
/// </summary>
/// <param name="Member">The member scoped into: a method, a property with code, or an operator.</param>
/// <param name="Collapsed">The paths (<see cref="FlowNodeDto.Path"/>) of the nodes the screen has collapsed; their children are left out.</param>
/// <param name="ShowsPlatformLibraries">Whether uses of the platform's own libraries are shown.</param>
public sealed record MethodFlowRequest(
  CodeBoxRef Member,
  IReadOnlyCollection<string> Collapsed,
  bool ShowsPlatformLibraries);
