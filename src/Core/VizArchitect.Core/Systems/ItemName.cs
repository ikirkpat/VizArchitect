using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// Rules for the names users give systems and components.
/// </summary>
public static class ItemName
{
  /// <summary>
  /// Whether two names count as the same name. Capital letters are ignored, so "Orders" and
  /// "orders" can't both be used in one system.
  /// </summary>
  public static bool IsSame(string first, string second)
  {
    return string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
  }

  /// <summary>
  /// Checks a name can be used.
  /// </summary>
  /// <exception cref="DomainRuleException">The name is empty or only spaces.</exception>
  public static void RequireValid(string name)
  {
    if (string.IsNullOrWhiteSpace(name))
    {
      throw new DomainRuleException("A name is required.");
    }
  }
}
