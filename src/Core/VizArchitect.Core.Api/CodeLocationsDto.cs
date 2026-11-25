using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// The open system's code locations: the one kept on this machine, the one shared with the system,
/// and which is used.
/// </summary>
/// <param name="MachinePath">This machine's own code location, as a full path, or null.</param>
/// <param name="SharedPath">
/// The shared code location, as a path relative to the system folder, or null.
/// </param>
/// <param name="PickedSource">Which one this machine uses, or null if none was picked.</param>
/// <param name="CannotShareReason">
/// Why the code location can't be shared yet (the system has never been saved), or null if it can.
/// </param>
public sealed record CodeLocationsDto(
  string? MachinePath,
  string? SharedPath,
  CodeLocationSource? PickedSource,
  string? CannotShareReason);
