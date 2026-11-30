namespace VizArchitect.Core.Api;

/// <summary>
/// What a type's box says it's built on, as found in its code.
/// </summary>
/// <param name="Inherits">The names of the types it inherits from, in the order found.</param>
/// <param name="Implements">The names of the interfaces it implements, in the order found.</param>
public sealed record BaseTypesDto(IReadOnlyList<string> Inherits, IReadOnlyList<string> Implements);
