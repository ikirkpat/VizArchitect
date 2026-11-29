namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// What the code levels show, as the View menu sets it. Screen state: never saved.
/// </summary>
/// <param name="ShowsPlatformLibraries">Whether the platform's own libraries are shown.</param>
/// <param name="ShowsExternalPackages">Whether external packages, platform libraries included, are shown.</param>
public sealed record CodeShowOptions(bool ShowsPlatformLibraries, bool ShowsExternalPackages)
{
  /// <summary>What the View menu starts with: external packages shown, platform libraries hidden.</summary>
  public static CodeShowOptions Default { get; } = new CodeShowOptions(false, true);
}
