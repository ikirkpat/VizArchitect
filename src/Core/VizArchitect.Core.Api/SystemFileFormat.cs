namespace VizArchitect.Core.Api;

/// <summary>
/// How a system file is named. A system folder holds exactly one system file at its top, which
/// describes the system and is what people open to open it.
/// </summary>
public static class SystemFileFormat
{
  /// <summary>
  /// The system file's extension, short for "VizArchitect System".
  /// </summary>
  public const string Extension = ".vas";
}
