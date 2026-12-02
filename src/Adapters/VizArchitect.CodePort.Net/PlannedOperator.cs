namespace VizArchitect.CodePort.Net;

/// <summary>
/// A planned C# operator, read from the name the planner typed: a symbol such as <c>+</c> or
/// <c>operator +</c>, its metadata name such as <c>op_Addition</c>, or <c>implicit</c> /
/// <c>explicit</c> for a conversion. Unary and binary operators that share a symbol are told apart
/// by how many parameters there are.
/// </summary>
/// <param name="Symbol">Its symbol, such as <c>+</c>; for a conversion, <c>implicit</c> or <c>explicit</c>.</param>
/// <param name="MetadataName">The name its documentation comment ID uses, such as <c>op_Addition</c>.</param>
/// <param name="IsConversion">Whether it's an <c>implicit</c> or <c>explicit</c> conversion.</param>
internal sealed record PlannedOperator(string Symbol, string MetadataName, bool IsConversion)
{
  private const string OperatorWord = "operator";
  private const string Implicit = "implicit";
  private const string Explicit = "explicit";
  private const string ImplicitName = "op_Implicit";
  private const string ExplicitName = "op_Explicit";

  private static readonly IReadOnlyDictionary<string, string> UnaryOperators = new Dictionary<string, string>
  {
    ["+"] = "op_UnaryPlus",
    ["-"] = "op_UnaryNegation",
    ["!"] = "op_LogicalNot",
    ["~"] = "op_OnesComplement",
    ["++"] = "op_Increment",
    ["--"] = "op_Decrement",
    ["true"] = "op_True",
    ["false"] = "op_False",
  };

  private static readonly IReadOnlyDictionary<string, string> BinaryOperators = new Dictionary<string, string>
  {
    ["+"] = "op_Addition",
    ["-"] = "op_Subtraction",
    ["*"] = "op_Multiply",
    ["/"] = "op_Division",
    ["%"] = "op_Modulus",
    ["=="] = "op_Equality",
    ["!="] = "op_Inequality",
    ["<"] = "op_LessThan",
    [">"] = "op_GreaterThan",
    ["<="] = "op_LessThanOrEqual",
    [">="] = "op_GreaterThanOrEqual",
    ["&"] = "op_BitwiseAnd",
    ["|"] = "op_BitwiseOr",
    ["^"] = "op_ExclusiveOr",
    ["<<"] = "op_LeftShift",
    [">>"] = "op_RightShift",
  };

  /// <summary>
  /// The operator a planned name stands for. A name that's no known symbol is kept as its own
  /// metadata name.
  /// </summary>
  /// <param name="name">The name as typed, without a parameter list.</param>
  /// <param name="parameterCount">How many parameters it has.</param>
  public static PlannedOperator Of(string name, int parameterCount)
  {
    string[] words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    if (words.Contains(Implicit))
    {
      return new PlannedOperator(Implicit, ImplicitName, true);
    }

    if (words.Contains(Explicit))
    {
      return new PlannedOperator(Explicit, ExplicitName, true);
    }

    string symbol = string.Join(string.Empty, words.Where(word => word != OperatorWord));
    string? metadataName = MetadataNameOf(symbol, parameterCount);
    if (metadataName is not null)
    {
      return new PlannedOperator(symbol, metadataName, false);
    }

    string? named = SymbolNamed(symbol);
    return new PlannedOperator(named ?? symbol, symbol, false);
  }

  private static string? MetadataNameOf(string symbol, int parameterCount)
  {
    IReadOnlyDictionary<string, string> first = parameterCount == 1 ? UnaryOperators : BinaryOperators;
    IReadOnlyDictionary<string, string> second = parameterCount == 1 ? BinaryOperators : UnaryOperators;
    return first.GetValueOrDefault(symbol) ?? second.GetValueOrDefault(symbol);
  }

  private static string? SymbolNamed(string metadataName)
  {
    IEnumerable<KeyValuePair<string, string>> all = UnaryOperators.Concat(BinaryOperators);
    return all.Where(pair => pair.Value == metadataName).Select(pair => pair.Key).FirstOrDefault();
  }
}
