using System.Text.RegularExpressions;

namespace VizArchitect.Domain.Common;

/// <summary>
/// The color picked for a region, such as <c>#A1B2C3</c>.
/// </summary>
public sealed partial record RegionColor
{
  // \z and not $, which would let a line break through at the end.
  private const string AllowedPattern = @"^#[0-9A-Fa-f]{6}\z";
  private const string FormatRule = "A color is a # and six digits or letters from A to F, such as #A1B2C3.";

  private RegionColor(string value)
  {
    Value = value;
  }

  /// <summary>
  /// The color as <c>#RRGGBB</c>, in capital letters.
  /// </summary>
  public string Value { get; }

  /// <summary>
  /// Makes a color from its <c>#RRGGBB</c> text. Capital letters are ignored.
  /// </summary>
  /// <exception cref="DomainRuleException">The text isn't a valid color.</exception>
  public static RegionColor Parse(string text)
  {
    if (!AllowedFormat().IsMatch(text))
    {
      throw new DomainRuleException($"\"{text}\" isn't a valid color. {FormatRule}");
    }

    return new RegionColor(text.ToUpperInvariant());
  }

  /// <inheritdoc />
  public override string ToString() => Value;

  [GeneratedRegex(AllowedPattern)]
  private static partial Regex AllowedFormat();
}
