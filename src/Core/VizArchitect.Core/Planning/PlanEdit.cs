namespace VizArchitect.Core.Planning;

/// <summary>
/// One edit made while a plan is open, before it's folded into the plan's entries.
/// </summary>
/// <param name="Kind">Add, edit or remove.</param>
/// <param name="Item">The item, at its place in the shown system; for an add, where the new item goes.</param>
/// <param name="Fields">
/// The item's fields after the edit, by the names in <see cref="PlanFields"/>: all of them for an add
/// or an edit (an edit's can hold a new <see cref="PlanFields.Id"/>), none for a remove.
/// </param>
public sealed record PlanEdit(PlanEditKind Kind, PlanItemRef Item, IReadOnlyDictionary<string, string?> Fields);
