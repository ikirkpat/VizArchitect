namespace VizArchitect.CodePort.TypeScript;

/// <summary>
/// The «kind» labels the map shows above TypeScript nodes' names, the same ones the Node reader
/// writes (<c>reader/src/kindLabels.ts</c>).
/// </summary>
public static class TypeScriptKindLabels
{
  /// <summary>A folder of code files.</summary>
  public const string Folder = "«folder»";

  /// <summary>A code file.</summary>
  public const string File = "«file»";

  /// <summary>A file's module: what the file exports.</summary>
  public const string Module = "«module»";

  /// <summary>A class.</summary>
  public const string Class = "«class»";

  /// <summary>An abstract class.</summary>
  public const string AbstractClass = "«abstract class»";

  /// <summary>An interface.</summary>
  public const string Interface = "«interface»";

  /// <summary>An enum.</summary>
  public const string Enum = "«enum»";

  /// <summary>A type alias.</summary>
  public const string TypeAlias = "«type»";

  /// <summary>A TypeScript namespace declaration (a type, not the namespace grouping).</summary>
  public const string Namespace = "«namespace»";

  /// <summary>A module's or namespace's function.</summary>
  public const string Function = "«function»";

  /// <summary>A module's or namespace's constant.</summary>
  public const string Constant = "«constant»";

  /// <summary>A method.</summary>
  public const string Method = "«method»";

  /// <summary>A property, or a getter and setter of one name.</summary>
  public const string Property = "«property»";

  /// <summary>A field.</summary>
  public const string Field = "«field»";

  /// <summary>A constructor.</summary>
  public const string Constructor = "«constructor»";

  /// <summary>An enum's value.</summary>
  public const string EnumValue = "«enum value»";
}
