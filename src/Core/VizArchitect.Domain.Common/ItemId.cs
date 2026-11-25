using System.Text.RegularExpressions;

namespace VizArchitect.Domain.Common;

/// <summary>
/// The ID a user types for a system, component or plan, such as <c>orders-api</c>. Item files are
/// named after it, so it only allows characters that are safe in a file name on every OS.
/// </summary>
public sealed partial record ItemId
{
  private const string AllowedPattern = "^[a-z][a-z0-9-]*$";
  private const string FormatRule =
    "An ID may only use lowercase letters, digits and hyphens, and must start with a letter.";

  private ItemId(string value)
  {
    Value = value;
  }

  /// <summary>
  /// The ID as typed.
  /// </summary>
  public string Value { get; }

  /// <summary>
  /// Makes an ID from what the user typed.
  /// </summary>
  /// <exception cref="DomainRuleException">The text isn't a valid ID.</exception>
  public static ItemId Parse(string text)
  {
    if (!AllowedFormat().IsMatch(text))
    {
      throw new DomainRuleException($"\"{text}\" isn't a valid ID. {FormatRule}");
    }

    return new ItemId(text);
  }

  /// <inheritdoc />
  public override string ToString() => Value;

  [GeneratedRegex(AllowedPattern)]
  private static partial Regex AllowedFormat();
}
