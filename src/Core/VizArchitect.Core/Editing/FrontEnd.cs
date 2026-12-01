namespace VizArchitect.Core.Editing;

/// <summary>
/// Which app this copy of Core runs in, so the edit lock can name it.
/// </summary>
public enum FrontEnd
{
  /// <summary>The desktop app.</summary>
  Desktop,

  /// <summary>The command-line app.</summary>
  CommandLine,
}
