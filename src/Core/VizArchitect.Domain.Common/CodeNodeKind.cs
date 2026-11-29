namespace VizArchitect.Domain.Common;

/// <summary>
/// The language-neutral kind of a node found in code. It decides the node's place in each grouping,
/// its shape on the map and which integration points it can have.
/// </summary>
public enum CodeNodeKind
{
  /// <summary>A namespace, or the language's equivalent.</summary>
  Namespace,

  /// <summary>A folder of code files.</summary>
  Folder,

  /// <summary>A code file.</summary>
  File,

  /// <summary>A type: a class, interface, record, struct, enum or delegate, for example.</summary>
  Type,

  /// <summary>A member of a type: a method, property, field or event, for example.</summary>
  Member,
}
