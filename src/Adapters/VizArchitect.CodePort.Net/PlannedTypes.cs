namespace VizArchitect.CodePort.Net;

/// <summary>
/// A planned parameter's or return type's text, such as <c>List&lt;int&gt;</c>, turned into the
/// forms the adapter writes once the code exists: the type part of a documentation comment ID
/// (<c>System.Collections.Generic.List{System.Int32}</c>) and the name the map shows
/// (<c>List&lt;int&gt;</c>). A short name is looked up in the types the system already has; one it
/// doesn't have that isn't built in or well known is taken to be in the namespace of the type
/// holding the member.
/// </summary>
internal static class PlannedTypes
{
  private const string ArraySuffix = "[]";
  private const string NullableSuffix = "?";
  private const string NullableFormat = "System.Nullable{{{0}}}";
  private const string MethodTypeParameterPrefix = "``";
  private const string ArgumentSeparator = ", ";
  private const char NamespaceSeparator = '.';

  // C#'s built-in type keywords, by the metadata names documentation comment IDs write.
  private static readonly IReadOnlyDictionary<string, string> BuiltInTypes = new Dictionary<string, string>
  {
    ["bool"] = "System.Boolean",
    ["byte"] = "System.Byte",
    ["sbyte"] = "System.SByte",
    ["char"] = "System.Char",
    ["decimal"] = "System.Decimal",
    ["double"] = "System.Double",
    ["float"] = "System.Single",
    ["int"] = "System.Int32",
    ["uint"] = "System.UInt32",
    ["long"] = "System.Int64",
    ["ulong"] = "System.UInt64",
    ["short"] = "System.Int16",
    ["ushort"] = "System.UInt16",
    ["object"] = "System.Object",
    ["string"] = "System.String",
  };

  // Types plans name often, by the namespace they're in.
  private static readonly IReadOnlyDictionary<string, string> WellKnownTypes = new Dictionary<string, string>
  {
    ["Action"] = "System",
    ["DateOnly"] = "System",
    ["DateTime"] = "System",
    ["DateTimeOffset"] = "System",
    ["Exception"] = "System",
    ["Func"] = "System",
    ["Guid"] = "System",
    ["TimeOnly"] = "System",
    ["TimeSpan"] = "System",
    ["Uri"] = "System",
    ["Dictionary"] = "System.Collections.Generic",
    ["HashSet"] = "System.Collections.Generic",
    ["ICollection"] = "System.Collections.Generic",
    ["IDictionary"] = "System.Collections.Generic",
    ["IEnumerable"] = "System.Collections.Generic",
    ["IList"] = "System.Collections.Generic",
    ["IReadOnlyCollection"] = "System.Collections.Generic",
    ["IReadOnlyDictionary"] = "System.Collections.Generic",
    ["IReadOnlyList"] = "System.Collections.Generic",
    ["ISet"] = "System.Collections.Generic",
    ["KeyValuePair"] = "System.Collections.Generic",
    ["List"] = "System.Collections.Generic",
    ["Queue"] = "System.Collections.Generic",
    ["Stack"] = "System.Collections.Generic",
    ["CancellationToken"] = "System.Threading",
    ["Task"] = "System.Threading.Tasks",
    ["ValueTask"] = "System.Threading.Tasks",
  };

  // The value types above: only these become System.Nullable{…} with a "?".
  private static readonly HashSet<string> ValueTypes = new HashSet<string>(StringComparer.Ordinal)
  {
    "bool",
    "byte",
    "sbyte",
    "char",
    "decimal",
    "double",
    "float",
    "int",
    "uint",
    "long",
    "ulong",
    "short",
    "ushort",
    "DateOnly",
    "DateTime",
    "DateTimeOffset",
    "Guid",
    "TimeOnly",
    "TimeSpan",
    "KeyValuePair",
    "CancellationToken",
    "ValueTask",
  };

  /// <summary>
  /// The type as a documentation comment ID writes it inside a member's parameter list.
  /// </summary>
  /// <param name="type">The type as written.</param>
  /// <param name="scope">Where a short type name is looked up.</param>
  /// <param name="methodTypeParameters">The member's own type parameters, such as <c>T</c>.</param>
  public static string DocIdOf(string type, PlannedTypeScope scope, IReadOnlyList<string> methodTypeParameters)
  {
    string trimmed = type.Trim();
    if (trimmed.EndsWith(ArraySuffix, StringComparison.Ordinal))
    {
      string element = trimmed.Substring(0, trimmed.Length - ArraySuffix.Length);
      return DocIdOf(element, scope, methodTypeParameters) + ArraySuffix;
    }

    if (trimmed.EndsWith(NullableSuffix, StringComparison.Ordinal))
    {
      string inner = trimmed.Substring(0, trimmed.Length - NullableSuffix.Length);
      string innerId = DocIdOf(inner, scope, methodTypeParameters);
      return IsValueType(inner) ? string.Format(NullableFormat, innerId) : innerId;
    }

    int typeParameter = IndexOf(methodTypeParameters, trimmed);
    if (typeParameter >= 0)
    {
      return MethodTypeParameterPrefix + typeParameter;
    }

    string name = NameWithoutArgumentsOf(trimmed);
    IReadOnlyList<string> arguments = ArgumentsOf(trimmed);
    string qualified = QualifiedNameOf(name, arguments.Count, scope);
    if (arguments.Count == 0)
    {
      return qualified;
    }

    IEnumerable<string> argumentIds = arguments.Select(argument => DocIdOf(argument, scope, methodTypeParameters));
    return qualified + "{" + string.Join(",", argumentIds) + "}";
  }

  /// <summary>
  /// The type as the map shows it in a member's name: without its namespace, with a nullable
  /// reference type's <c>?</c> left out, and with a space after each comma between type arguments.
  /// </summary>
  public static string ShownOf(string type)
  {
    string trimmed = type.Trim();
    if (trimmed.EndsWith(ArraySuffix, StringComparison.Ordinal))
    {
      return ShownOf(trimmed.Substring(0, trimmed.Length - ArraySuffix.Length)) + ArraySuffix;
    }

    if (trimmed.EndsWith(NullableSuffix, StringComparison.Ordinal))
    {
      string inner = trimmed.Substring(0, trimmed.Length - NullableSuffix.Length);
      return IsValueType(inner) ? ShownOf(inner) + NullableSuffix : ShownOf(inner);
    }

    string name = NameWithoutArgumentsOf(trimmed);
    string shortName = name.Substring(name.LastIndexOf(NamespaceSeparator) + 1);
    IReadOnlyList<string> arguments = ArgumentsOf(trimmed);
    if (arguments.Count == 0)
    {
      return shortName;
    }

    return shortName + "<" + string.Join(ArgumentSeparator, arguments.Select(ShownOf)) + ">";
  }

  /// <summary>
  /// A generic name's type arguments or parameters, such as <c>string</c> and <c>List&lt;int&gt;</c>
  /// in <c>Dictionary&lt;string, List&lt;int&gt;&gt;</c>; none for a name that isn't generic.
  /// </summary>
  public static IReadOnlyList<string> ArgumentsOf(string name)
  {
    int open = name.IndexOf('<');
    if (open < 0 || !name.EndsWith('>'))
    {
      return Array.Empty<string>();
    }

    string inside = name.Substring(open + 1, name.Length - open - 2);
    return SplitAtTopLevelCommas(inside);
  }

  /// <summary>A generic name without its angle brackets, such as <c>Dictionary</c>.</summary>
  public static string NameWithoutArgumentsOf(string name)
  {
    int open = name.IndexOf('<');
    return open < 0 ? name.Trim() : name.Substring(0, open).Trim();
  }

  private static bool IsValueType(string type)
  {
    string name = NameWithoutArgumentsOf(type.Trim());
    return ValueTypes.Contains(name);
  }

  // A built-in type's metadata name, a name written with its namespace as is, then the system's
  // own type, then a well-known type, and last a guess in the holder's namespace.
  private static string QualifiedNameOf(string name, int arity, PlannedTypeScope scope)
  {
    if (BuiltInTypes.TryGetValue(name, out string? builtIn))
    {
      return builtIn;
    }

    if (name.Contains(NamespaceSeparator))
    {
      return name;
    }

    string? known = scope.KnownTypes.FullNameOf(name, arity, scope.NamespaceName);
    if (known is not null)
    {
      return known;
    }

    if (WellKnownTypes.TryGetValue(name, out string? wellKnownNamespace))
    {
      return wellKnownNamespace + NamespaceSeparator + name;
    }

    if (scope.NamespaceName is null)
    {
      return name;
    }

    return scope.NamespaceName + NamespaceSeparator + name;
  }

  private static int IndexOf(IReadOnlyList<string> names, string name)
  {
    for (int index = 0; index < names.Count; index++)
    {
      if (names[index] == name)
      {
        return index;
      }
    }

    return -1;
  }

  private static List<string> SplitAtTopLevelCommas(string text)
  {
    List<string> parts = new List<string>();
    int depth = 0;
    int start = 0;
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
      else if (character == ',' && depth == 0)
      {
        parts.Add(text.Substring(start, index - start).Trim());
        start = index + 1;
      }
    }

    parts.Add(text.Substring(start).Trim());
    return parts;
  }
}
