using VizArchitect.App.Cli.Text;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// Reads <c>--detail name=value</c>, given once per value. Values given for the same name make a
/// list, one value per line, as list details hold them.
/// </summary>
public static class DetailOptions
{
  private const char Separator = '=';
  private const string ListSeparator = "\n";

  /// <summary>
  /// The details the options give, by name.
  /// </summary>
  /// <exception cref="FormatException">An option has no name or no <c>=</c>.</exception>
  public static Dictionary<string, string> Parse(IReadOnlyList<string> texts)
  {
    Dictionary<string, string> details = new Dictionary<string, string>();
    foreach (string text in texts)
    {
      int separator = text.IndexOf(Separator);
      if (separator <= 0)
      {
        throw new FormatException(string.Format(CliText.DetailWithoutEqualsFormat, text));
      }

      string name = text.Substring(0, separator).Trim();
      string value = text.Substring(separator + 1).Trim();
      if (details.TryGetValue(name, out string? earlier))
      {
        value = earlier + ListSeparator + value;
      }

      details[name] = value;
    }

    return details;
  }
}
