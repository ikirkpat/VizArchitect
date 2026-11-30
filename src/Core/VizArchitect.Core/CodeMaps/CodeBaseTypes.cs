namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// What a type's box says it's built on: the names of the types it inherits from and of the
/// interfaces it implements, as found in its code. A name the code doesn't have any more is shown
/// from its key.
/// </summary>
/// <param name="Inherits">The names of the types it inherits from, in the order found.</param>
/// <param name="Implements">The names of the interfaces it implements, in the order found.</param>
public sealed record CodeBaseTypes(IReadOnlyList<string> Inherits, IReadOnlyList<string> Implements);
