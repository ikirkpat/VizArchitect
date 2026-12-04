using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// The full names of the types a system already has, written or planned, found by their short
/// name, so a planned member's parameter type written as <c>Money</c> becomes the
/// <c>Shop.Domain.Money</c> the system has rather than a guess.
/// </summary>
internal sealed class KnownTypeNames
{
  private const string TypePrefix = "T:";
  private const char NamespaceSeparator = '.';
  private const char ArityMark = '`';

  private readonly ILookup<string, string> fullNamesByShortName;

  /// <summary>
  /// Indexes these type keys; keys that aren't C# type keys are left out.
  /// </summary>
  public KnownTypeNames(IEnumerable<CodeKey> typeKeys)
  {
    fullNamesByShortName = typeKeys
      .Select(key => key.Value)
      .Where(value => value.StartsWith(TypePrefix, StringComparison.Ordinal))
      .Select(value => value.Substring(TypePrefix.Length))
      .Distinct()
      .ToLookup(ShortNameOf, WithoutArity);
  }

  /// <summary>
  /// The full name of the type with this short name and number of type arguments: the one in
  /// <paramref name="namespaceName"/> if there's one there, otherwise the only one the system has.
  /// Null when the system has none, or several elsewhere.
  /// </summary>
  /// <param name="name">The type's name without its namespace or type arguments, such as <c>Box</c>.</param>
  /// <param name="arity">How many type arguments it's written with.</param>
  /// <param name="namespaceName">The namespace of the type holding the member, or null.</param>
  public string? FullNameOf(string name, int arity, string? namespaceName)
  {
    string shortName = arity == 0 ? name : name + ArityMark + arity;
    List<string> candidates = fullNamesByShortName[shortName].ToList();
    string? besideHolder = candidates.FirstOrDefault(candidate => IsIn(candidate, name, namespaceName));
    if (besideHolder is not null)
    {
      return besideHolder;
    }

    return candidates.Count == 1 ? candidates[0] : null;
  }

  private static bool IsIn(string fullName, string name, string? namespaceName)
  {
    return namespaceName is not null && fullName == namespaceName + NamespaceSeparator + name;
  }

  private static string ShortNameOf(string fullName)
  {
    return fullName.Substring(fullName.LastIndexOf(NamespaceSeparator) + 1);
  }

  private static string WithoutArity(string fullName)
  {
    int arityMark = fullName.LastIndexOf(ArityMark);
    int lastDot = fullName.LastIndexOf(NamespaceSeparator);
    return arityMark > lastDot ? fullName.Substring(0, arityMark) : fullName;
  }
}
