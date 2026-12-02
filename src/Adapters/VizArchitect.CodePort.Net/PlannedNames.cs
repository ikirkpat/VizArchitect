namespace VizArchitect.CodePort.Net;

/// <summary>
/// The names the map will show for planned C# members once they're written, in the same form
/// <see cref="NodeNames"/> gives written ones: a method's or constructor's name with its parameter
/// types (<c>Pay(string, int)</c>), an indexer's <c>this[string]</c>, and an operator's
/// <c>operator +(Money, Money)</c> or <c>implicit operator Money(int)</c>. Other items keep the
/// name typed.
/// </summary>
internal static class PlannedNames
{
  private const string IndexerName = "this";
  private const string OperatorFormat = "operator {0}({1})";
  private const string ConversionFormat = "{0} operator {1}({2})";
  private const string MethodFormat = "{0}({1})";
  private const string IndexerFormat = "this[{0}]";
  private const string TypeSeparator = ", ";

  /// <summary>
  /// The name as typed, without a parameter list the map added (<c>Pay(string)</c> is <c>Pay</c>,
  /// <c>this[string]</c> is <c>this</c>), so a name read back from the map can be planned again.
  /// </summary>
  public static string BaseOf(string name)
  {
    string trimmed = name.Trim();
    if (trimmed.StartsWith(IndexerName + "[", StringComparison.Ordinal))
    {
      return IndexerName;
    }

    int open = trimmed.IndexOf('(');
    return open < 0 ? trimmed : trimmed.Substring(0, open).Trim();
  }

  /// <summary>
  /// The name the map will show for a planned member.
  /// </summary>
  /// <param name="kindLabel">Its label, such as «method».</param>
  /// <param name="name">Its name as typed, or as the map shows it.</param>
  /// <param name="parameters">Its parameters.</param>
  /// <param name="returnType">Its return type as written, or null.</param>
  public static string Of(string kindLabel, string name, IReadOnlyList<PlannedParameter> parameters, string? returnType)
  {
    string baseName = BaseOf(name);
    string types = string.Join(TypeSeparator, parameters.Select(parameter => PlannedTypes.ShownOf(parameter.Type)));
    switch (kindLabel)
    {
      case CSharpKindLabels.Method:
      case CSharpKindLabels.Constructor:
        return string.Format(MethodFormat, baseName, types);
      case CSharpKindLabels.Indexer:
        return string.Format(IndexerFormat, types);
      case CSharpKindLabels.Operator:
        return OperatorName(baseName, parameters.Count, types, returnType);
      default:
        return baseName;
    }
  }

  private static string OperatorName(string baseName, int parameterCount, string types, string? returnType)
  {
    PlannedOperator planned = PlannedOperator.Of(baseName, parameterCount);
    if (!planned.IsConversion)
    {
      return string.Format(OperatorFormat, planned.Symbol, types);
    }

    string shownReturn = returnType is null ? string.Empty : PlannedTypes.ShownOf(returnType);
    return string.Format(ConversionFormat, planned.Symbol, shownReturn, types);
  }
}
