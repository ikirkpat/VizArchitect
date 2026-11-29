namespace VizArchitect.Domain.Common;

/// <summary>
/// The name of a node found in code, such as <c>M:Orders.OrderService.Save(Orders.Order)</c>. It's an
/// opaque key that a language adapter makes: stable across machines, and unique within its build
/// unit or external package. Nothing but the adapter that made it reads its parts.
/// </summary>
public sealed record CodeKey
{
  private CodeKey(string value)
  {
    Value = value;
  }

  /// <summary>
  /// The key, with no spaces around it.
  /// </summary>
  public string Value { get; }

  /// <summary>
  /// Makes a key from a language adapter's text, without the spaces around it.
  /// </summary>
  /// <exception cref="DomainRuleException">The text is blank.</exception>
  public static CodeKey Parse(string text)
  {
    string trimmed = text.Trim();
    if (trimmed.Length == 0)
    {
      throw new DomainRuleException("A code key can't be blank.");
    }

    return new CodeKey(trimmed);
  }

  /// <inheritdoc />
  public override string ToString() => Value;
}
