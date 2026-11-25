namespace VizArchitect.Domain.Common;

/// <summary>
/// Thrown when a folder can't be read as a system folder: it isn't one, or one of its files can't
/// be read. The message is written for the user and names the file at fault.
/// </summary>
public class SystemFolderException : Exception
{
  /// <summary>
  /// Creates the exception with a message for the user.
  /// </summary>
  public SystemFolderException(string message, Exception? innerException = null)
    : base(message, innerException)
  {
  }
}
