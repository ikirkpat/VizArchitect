namespace VizArchitect.Core.Api;

/// <summary>
/// How a plan file is named. Each plan is saved as <c>plans/&lt;plan-id&gt;.vap</c> in its system
/// folder, and names its system's file, so opening a plan file can open its system.
/// </summary>
public static class PlanFileFormat
{
  /// <summary>
  /// The plan file's extension, short for "VizArchitect Plan".
  /// </summary>
  public const string Extension = ".vap";
}
