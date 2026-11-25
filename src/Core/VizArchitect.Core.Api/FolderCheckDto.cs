namespace VizArchitect.Core.Api;

/// <summary>
/// Whether a folder can take a new system.
/// </summary>
/// <param name="IsUsable">Whether the folder is empty or doesn't exist yet.</param>
/// <param name="Reason">Why it can't be used, for the user; null when it can.</param>
public readonly record struct FolderCheckDto(bool IsUsable, string? Reason);
