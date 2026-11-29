namespace VizArchitect.CodePort;

/// <summary>
/// The kind of link a language adapter finds in code.
/// </summary>
public enum CodeLinkKind
{
  /// <summary>A type or member uses a type or member.</summary>
  Calls,

  /// <summary>A type is built on a base type, or an interface on a base interface.</summary>
  Inherits,

  /// <summary>A class or struct fulfills an interface.</summary>
  Implements,
}
