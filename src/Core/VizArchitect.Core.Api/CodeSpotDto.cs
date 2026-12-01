using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// Where a box's code is on this machine, so it can be opened in a code editor, or why it can't be.
/// </summary>
/// <param name="FilePath">The full path of its file on this machine; null when there's a problem.</param>
/// <param name="Path">Its file as a path inside the code location; null when that isn't known.</param>
/// <param name="Line">The 1-based line of its name, for a type or member; null for a file or build unit.</param>
/// <param name="Problem">Why its code can't be opened, written for the user; null when it can.</param>
public sealed record CodeSpotDto(
  string? FilePath,
  CodePath? Path,
  int? Line,
  string? Problem);
