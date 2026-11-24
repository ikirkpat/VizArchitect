namespace VizArchitect.Core.Storage;

/// <summary>
/// Whether a folder can hold a new system, and if not, why.
/// </summary>
public sealed class FolderCheck
{
  private FolderCheck(bool isUsable, string? reason)
  {
    IsUsable = isUsable;
    Reason = reason;
  }

  /// <summary>
  /// Whether a new system can be saved there.
  /// </summary>
  public bool IsUsable { get; }

  /// <summary>
  /// Why it can't, written for the user. Null when it can.
  /// </summary>
  public string? Reason { get; }

  /// <summary>
  /// The folder can be used.
  /// </summary>
  public static FolderCheck Usable() => new FolderCheck(true, null);

  /// <summary>
  /// The folder can't be used, for this reason.
  /// </summary>
  public static FolderCheck NotUsable(string reason) => new FolderCheck(false, reason);
}
