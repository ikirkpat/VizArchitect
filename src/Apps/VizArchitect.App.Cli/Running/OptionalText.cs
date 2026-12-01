namespace VizArchitect.App.Cli.Running;

/// <summary>
/// Reads an optional text option: blank text means none. On an edit, an option left out keeps
/// what was there.
/// </summary>
public static class OptionalText
{
  /// <summary>
  /// The text, trimmed, or null when it's missing or blank.
  /// </summary>
  public static string? Of(string? text)
  {
    if (string.IsNullOrWhiteSpace(text))
    {
      return null;
    }

    return text.Trim();
  }

  /// <summary>
  /// An edited optional text: the current one when the option was left out, otherwise what was
  /// given, with blank meaning none.
  /// </summary>
  public static string? Edited(string? given, string? current)
  {
    if (given is null)
    {
      return current;
    }

    return Of(given);
  }
}
