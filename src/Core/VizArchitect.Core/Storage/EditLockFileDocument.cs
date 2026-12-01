namespace VizArchitect.Core.Storage;

/// <summary>
/// What the edit lock file holds.
/// </summary>
/// <param name="Holder">Which app holds the lock.</param>
/// <param name="HolderId">The holder's own ID.</param>
/// <param name="Machine">The machine it was taken on.</param>
/// <param name="Since">When it was taken.</param>
/// <param name="LastActivity">When its holder last showed it was still working.</param>
public sealed record EditLockFileDocument(
  string Holder,
  string HolderId,
  string Machine,
  DateTimeOffset Since,
  DateTimeOffset LastActivity);
