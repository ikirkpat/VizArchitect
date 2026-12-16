namespace VizArchitect.CodePort.TypeScript;

/// <summary>
/// Reads the parameter types out of a member's parameters detail, one parameter per line as the
/// reader writes them and a planner types them: <c>page: number = 1</c>, <c>...names: string[]</c>,
/// <c>{ id }: Student</c>. A type is what follows the name's <c>: </c>, up to a default value.
/// </summary>
internal static class TypeScriptParameters
{
  private const string TypeMark = ": ";
  private const string DefaultMark = " = ";
  private const string RestMark = "...";
  private const string UnknownType = "any";
  private const string Openers = "([{<";
  private const string Closers = ")]}>";

  /// <summary>The type of each parameter, in order.</summary>
  public static IReadOnlyList<string> TypesOf(string parametersText)
  {
    return parametersText
      .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
      .Select(TypeOf)
      .ToList();
  }

  private static string TypeOf(string parameter)
  {
    int typeStart = IndexAtTopLevel(parameter, TypeMark, 0);
    if (typeStart < 0)
    {
      return WithRestMark(parameter, UnknownType);
    }

    typeStart += TypeMark.Length;
    int defaultStart = IndexAtTopLevel(parameter, DefaultMark, typeStart);
    string type = parameter.Substring(typeStart);
    if (defaultStart >= 0)
    {
      type = parameter.Substring(typeStart, defaultStart - typeStart);
    }

    return WithRestMark(parameter, type.Trim());
  }

  private static string WithRestMark(string parameter, string type)
  {
    if (!parameter.StartsWith(RestMark, StringComparison.Ordinal))
    {
      return type;
    }

    return RestMark + type;
  }

  // Where the mark is first written outside any brackets, from this place on; -1 when it isn't.
  // The > of an arrow (=>) closes nothing.
  private static int IndexAtTopLevel(string text, string mark, int from)
  {
    int depth = 0;
    for (int index = 0; index < text.Length; index++)
    {
      char character = text[index];
      if (Openers.Contains(character))
      {
        depth++;
      }
      else if (Closers.Contains(character) && !IsArrow(text, index))
      {
        depth--;
      }
      else if (index >= from && depth == 0 && string.CompareOrdinal(text, index, mark, 0, mark.Length) == 0)
      {
        return index;
      }
    }

    return -1;
  }

  private static bool IsArrow(string text, int index)
  {
    return text[index] == '>' && index > 0 && text[index - 1] == '=';
  }
}
