namespace VizArchitect.Core.Storage;

/// <summary>
/// What <c>code-artifacts.json</c>, at the top of a code artifacts folder on this machine, holds:
/// the folder's format version, the ID of the system it was saved for, and when that system's code
/// was last read here.
/// </summary>
public sealed record CodeArtifactsFileDocument(
  int FormatVersion,
  string SystemId,
  DateTimeOffset? LastRefreshedAt);
