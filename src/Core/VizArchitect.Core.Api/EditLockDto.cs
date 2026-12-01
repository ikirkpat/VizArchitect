namespace VizArchitect.Core.Api;

/// <summary>
/// Who holds the open system's edit lock: only the holder can change the system.
/// </summary>
/// <param name="Holder">Which app holds it.</param>
/// <param name="Since">When it took the lock.</param>
/// <param name="Machine">The machine it took the lock on.</param>
/// <param name="IsMine">Whether this open system holds it.</param>
/// <param name="CanTakeOver">Whether it can be taken over: it's another app's command-line session.</param>
public sealed record EditLockDto(
  EditLockHolder Holder,
  DateTimeOffset Since,
  string Machine,
  bool IsMine,
  bool CanTakeOver);
