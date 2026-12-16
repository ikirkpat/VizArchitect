namespace VizArchitect.CodePort;

/// <summary>
/// One detail field a planned code item can have, such as a method's return type.
/// </summary>
/// <param name="Name">The field's name, its key in the item's details.</param>
/// <param name="Label">The label the user sees.</param>
/// <param name="IsList">Whether it holds a list (one value per line), such as parameters.</param>
/// <param name="IsSignature">
/// Whether changing it in a plan changes a member's signature, so its callers are marked.
/// </param>
public sealed record CodeDetailField(string Name, string Label, bool IsList, bool IsSignature = false);
