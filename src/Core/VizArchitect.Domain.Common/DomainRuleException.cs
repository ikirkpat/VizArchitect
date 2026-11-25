namespace VizArchitect.Domain.Common;

/// <summary>
/// Thrown when a change would break one of the domain's rules, such as a duplicate component ID.
/// The message is written for the user.
/// </summary>
public class DomainRuleException : Exception
{
  /// <summary>
  /// Creates the exception with a message for the user.
  /// </summary>
  public DomainRuleException(string message)
    : base(message)
  {
  }
}
