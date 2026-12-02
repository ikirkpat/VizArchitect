using VizArchitect.Core.Planning;

namespace VizArchitect.Core.Storage;

/// <summary>
/// One entry in a plan file: the item it touches, what it does to it, and its fields.
/// </summary>
/// <param name="Change">Added, removed or changed.</param>
/// <param name="Item">The item, named the way the actual state names it.</param>
/// <param name="Fields">Its fields, by the names in <see cref="PlanFields"/>; left out when it has none.</param>
public sealed record PlanEntryFileDocument(
  PlanEntryChange Change,
  PlanItemFileDocument Item,
  IReadOnlyDictionary<string, string?>? Fields);
