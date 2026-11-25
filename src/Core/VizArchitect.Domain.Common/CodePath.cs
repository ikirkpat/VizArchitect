namespace VizArchitect.Domain.Common;

/// <summary>
/// Where one build unit's code is: a file or folder, as a path relative to the system's code
/// location, such as <c>src/Orders.Api/Orders.Api.csproj</c>. It always uses <c>/</c> and never
/// leaves the code location, so it works on every machine and OS whose code location points at the
/// same code.
/// </summary>
public sealed record CodePath
{
  private const char Separator = '/';
  private const string CurrentFolder = ".";
  private const string ParentFolder = "..";

  private CodePath(string value)
  {
    Value = value;
  }

  /// <summary>
  /// The path relative to the code location, with <c>/</c> between its parts.
  /// </summary>
  public string Value { get; }

  /// <summary>
  /// Makes a code path from a path relative to the code location. Either kind of slash is
  /// accepted, and <c>.</c> and <c>..</c> parts are worked out.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// The path is blank, isn't relative, or leaves the code location.
  /// </exception>
  public static CodePath Parse(string relativePath)
  {
    string slashed = relativePath.Trim().Replace('\\', Separator);
    if (IsRooted(slashed))
    {
      throw new DomainRuleException($"\"{relativePath}\" must be a path inside the code location, not a full path.");
    }

    List<string> parts = PartsOf(slashed, relativePath);
    if (parts.Count == 0)
    {
      throw new DomainRuleException("A code path can't be blank.");
    }

    string value = string.Join(Separator, parts);
    return new CodePath(value);
  }

  /// <inheritdoc />
  public override string ToString() => Value;

  // Checked by hand rather than with Path.IsPathRooted, which only knows the running OS's rules.
  private static bool IsRooted(string slashed)
  {
    if (slashed.StartsWith(Separator))
    {
      return true;
    }

    bool hasDriveLetter = slashed.Length >= 2 && char.IsAsciiLetter(slashed[0]) && slashed[1] == ':';
    return hasDriveLetter;
  }

  private static List<string> PartsOf(string slashed, string relativePath)
  {
    List<string> parts = new List<string>();
    foreach (string part in slashed.Split(Separator))
    {
      if (part.Length == 0 || part == CurrentFolder)
      {
        continue;
      }

      if (part != ParentFolder)
      {
        parts.Add(part);
        continue;
      }

      if (parts.Count == 0)
      {
        throw new DomainRuleException($"\"{relativePath}\" leaves the code location. A code path must stay inside it.");
      }

      parts.RemoveAt(parts.Count - 1);
    }

    return parts;
  }
}
