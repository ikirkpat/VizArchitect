namespace VizArchitect.CodePort.Net;

/// <summary>
/// One parameter of a planned method, indexer, constructor or operator, read from the line the
/// planner typed, such as <c>ref int count</c> or <c>Dictionary&lt;string, int&gt; totals = null</c>:
/// its type as written, and whether it's passed by reference (<c>ref</c>, <c>out</c> or <c>in</c>).
/// </summary>
/// <param name="Type">Its type as written, such as <c>List&lt;int&gt;</c>.</param>
/// <param name="IsByReference">Whether it's passed by <c>ref</c>, <c>out</c> or <c>in</c>.</param>
internal sealed record PlannedParameter(string Type, bool IsByReference)
{
  private const char LineSeparator = '\n';

  private static readonly HashSet<string> ByReferenceModifiers = new HashSet<string>(StringComparer.Ordinal)
  {
    "ref",
    "out",
    "in",
  };

  private static readonly HashSet<string> OtherModifiers = new HashSet<string>(StringComparer.Ordinal)
  {
    "params",
    "this",
    "scoped",
    "readonly",
  };

  /// <summary>
  /// The parameters in a planned member's parameters detail, one per line; blank lines are skipped.
  /// </summary>
  public static IReadOnlyList<PlannedParameter> ListOf(string parametersText)
  {
    return parametersText
      .Split(LineSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
      .Select(Parse)
      .ToList();
  }

  /// <summary>
  /// Reads one parameter line: its leading modifiers, then its type, which ends at the first space
  /// outside angle brackets or parentheses.
  /// </summary>
  public static PlannedParameter Parse(string text)
  {
    string rest = text.Trim();
    bool isByReference = false;
    string word = FirstWordOf(rest);
    while (ByReferenceModifiers.Contains(word) || OtherModifiers.Contains(word))
    {
      isByReference = isByReference || ByReferenceModifiers.Contains(word);
      rest = rest.Substring(word.Length).TrimStart();
      word = FirstWordOf(rest);
    }

    return new PlannedParameter(TypeAtStartOf(rest), isByReference);
  }

  private static string FirstWordOf(string text)
  {
    int end = text.IndexOfAny(new[] { ' ', '\t' });
    return end < 0 ? text : text.Substring(0, end);
  }

  private static string TypeAtStartOf(string text)
  {
    int depth = 0;
    for (int index = 0; index < text.Length; index++)
    {
      char character = text[index];
      if (character is '<' or '(')
      {
        depth++;
      }
      else if (character is '>' or ')')
      {
        depth--;
      }
      else if (char.IsWhiteSpace(character) && depth == 0)
      {
        return text.Substring(0, index);
      }
    }

    return text;
  }
}
