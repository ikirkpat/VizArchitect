using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// The external systems part of the system: the systems it talks to. Every rule about external
/// systems is checked here.
/// </summary>
public sealed partial class SoftwareSystem
{
  private readonly List<ExternalSystem> externalSystems = new List<ExternalSystem>();

  /// <summary>
  /// The systems this system talks to, in the order they were added.
  /// </summary>
  public IReadOnlyList<ExternalSystem> ExternalSystems => externalSystems;

  /// <summary>
  /// Adds an external system.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// The name is blank, or the open system or another external system already has the ID or name.
  /// </exception>
  public void AddExternalSystem(ItemId id, string name, string? description)
  {
    RequireExternalSystemIsUnique(null, id, name);

    ExternalSystem externalSystem = new ExternalSystem(id, name, description, Id);
    externalSystems.Add(externalSystem);
  }

  /// <summary>
  /// Changes an external system's ID, name and description. Links to and from it follow a new ID.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no external system with <paramref name="currentId"/>, the name is blank, or the open
  /// system or another external system already has the new ID or name.
  /// </exception>
  public void EditExternalSystem(ItemId currentId, ItemId id, string name, string? description)
  {
    int index = IndexOfExternalSystem(currentId);
    RequireExternalSystemIsUnique(currentId, id, name);

    externalSystems[index] = new ExternalSystem(id, name, description, Id);

    LinkEnd before = LinkEnd.ForExternalSystem(currentId);
    LinkEnd after = LinkEnd.ForExternalSystem(id);
    RePointLinks(end => Replaced(end, before, after));
    RePointRegionsTo(CodeOwner.ForExternalSystem(currentId), CodeOwner.ForExternalSystem(id));
  }

  /// <summary>
  /// Removes an external system, with the links to and from it.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no external system with that ID.</exception>
  public void RemoveExternalSystem(ItemId id)
  {
    int index = IndexOfExternalSystem(id);
    externalSystems.RemoveAt(index);

    LinkEnd removed = LinkEnd.ForExternalSystem(id);
    DropLinksTouching(end => end == removed);
    DropFromRegions(owner => owner.ExternalSystemId == id);
  }

  private void MoveExternalSystemsTo(ItemId systemId)
  {
    for (int index = 0; index < externalSystems.Count; index++)
    {
      ExternalSystem externalSystem = externalSystems[index];
      externalSystems[index] = new ExternalSystem(externalSystem.Id, externalSystem.Name, externalSystem.Description, systemId);
    }
  }

  private int IndexOfExternalSystem(ItemId id)
  {
    int index = externalSystems.FindIndex(externalSystem => externalSystem.Id == id);
    if (index < 0)
    {
      throw new DomainRuleException($"There's no external system with the ID \"{id}\".");
    }

    return index;
  }

  // A system's ID and name tell it apart from the open system and every other external system.
  private void RequireExternalSystemIsUnique(ItemId? ownId, ItemId id, string name)
  {
    ItemName.RequireValid(name);

    if (id == Id)
    {
      throw new DomainRuleException($"The open system already has the ID \"{id}\".");
    }

    if (ItemName.IsSame(Name, name))
    {
      throw new DomainRuleException($"The open system is already named \"{Name}\".");
    }

    foreach (ExternalSystem other in externalSystems)
    {
      if (other.Id == ownId)
      {
        continue;
      }

      if (other.Id == id)
      {
        throw new DomainRuleException($"Another external system already has the ID \"{id}\".");
      }

      if (ItemName.IsSame(other.Name, name))
      {
        throw new DomainRuleException($"Another external system is already named \"{other.Name}\".");
      }
    }
  }

  // The open system's new ID and name mustn't be an external system's.
  private void RequireDetailsDifferFromExternalSystems(ItemId id, string name)
  {
    foreach (ExternalSystem externalSystem in externalSystems)
    {
      if (externalSystem.Id == id)
      {
        throw new DomainRuleException($"The external system \"{externalSystem.Name}\" already has the ID \"{id}\".");
      }

      if (ItemName.IsSame(externalSystem.Name, name))
      {
        throw new DomainRuleException($"An external system is already named \"{externalSystem.Name}\".");
      }
    }
  }
}
