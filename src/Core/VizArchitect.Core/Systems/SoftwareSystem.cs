namespace VizArchitect.Core.Systems;

/// <summary>
/// A user-defined system: the top level of the map. Called "System" in the domain; named
/// <c>SoftwareSystem</c> in code because <c>System</c> is .NET's root namespace.
/// </summary>
/// <remarks>
/// Its components and <see cref="LastRefreshedAt"/> make up the system's actual state.
/// Every rule about the system and its components is checked here.
/// </remarks>
public sealed class SoftwareSystem
{
  private readonly List<Component> components = new List<Component>();

  /// <summary>
  /// Creates a system with no components whose code has never been read.
  /// </summary>
  /// <exception cref="DomainRuleException">The name is blank.</exception>
  public SoftwareSystem(ItemId id, string name, string? description)
  {
    ItemName.RequireValid(name);

    Id = id;
    Name = name;
    Description = description;
  }

  /// <summary>
  /// Rebuilds a system as it was saved. The same rules apply as when it was made.
  /// </summary>
  /// <exception cref="DomainRuleException">The saved system breaks a rule.</exception>
  public static SoftwareSystem Restore(
    ItemId id,
    string name,
    string? description,
    string? sharedCodeLocation,
    DateTimeOffset? lastRefreshedAt,
    IEnumerable<Component> components)
  {
    SoftwareSystem system = new SoftwareSystem(id, name, description);
    system.SharedCodeLocation = sharedCodeLocation;
    system.LastRefreshedAt = lastRefreshedAt;

    foreach (Component component in components)
    {
      system.AddComponent(component.Id, component.Name, component.Description);
    }

    return system;
  }

  /// <summary>
  /// The system's ID.
  /// </summary>
  public ItemId Id { get; private set; }

  /// <summary>
  /// The system's name.
  /// </summary>
  public string Name { get; private set; }

  /// <summary>
  /// An optional description.
  /// </summary>
  public string? Description { get; private set; }

  /// <summary>
  /// The code location shared with everyone who opens the system: a path relative to the system
  /// folder. Null when there isn't one.
  /// </summary>
  public string? SharedCodeLocation { get; private set; }

  /// <summary>
  /// When the code was last read. Null until the first refresh.
  /// </summary>
  public DateTimeOffset? LastRefreshedAt { get; private set; }

  /// <summary>
  /// The system's components.
  /// </summary>
  public IReadOnlyList<Component> Components => components;

  /// <summary>
  /// Changes the system's ID, name and description. Every component's owner ID follows a new ID.
  /// </summary>
  /// <exception cref="DomainRuleException">The name is blank.</exception>
  public void EditDetails(ItemId id, string name, string? description)
  {
    ItemName.RequireValid(name);

    Id = id;
    Name = name;
    Description = description;
    MoveComponentsTo(id);
  }

  /// <summary>
  /// Sets the code location shared with everyone who opens the system: a path relative to the
  /// system folder, or null for none.
  /// </summary>
  public void SetSharedCodeLocation(string? relativePath)
  {
    SharedCodeLocation = relativePath;
  }

  /// <summary>
  /// Adds a component.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// The name is blank, or another component already has the ID or name.
  /// </exception>
  public void AddComponent(ItemId id, string name, string? description)
  {
    RequireComponentIsUnique(null, id, name);

    Component component = new Component(id, name, description, Id);
    components.Add(component);
  }

  /// <summary>
  /// Changes a component's ID, name and description.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no component with <paramref name="currentId"/>, the name is blank, or another
  /// component already has the new ID or name.
  /// </exception>
  public void EditComponent(ItemId currentId, ItemId id, string name, string? description)
  {
    int index = IndexOfComponent(currentId);
    RequireComponentIsUnique(currentId, id, name);

    components[index] = new Component(id, name, description, Id);
  }

  /// <summary>
  /// Removes a component.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no component with that ID.</exception>
  public void RemoveComponent(ItemId id)
  {
    int index = IndexOfComponent(id);
    components.RemoveAt(index);
  }

  private void MoveComponentsTo(ItemId systemId)
  {
    for (int index = 0; index < components.Count; index++)
    {
      Component component = components[index];
      components[index] = new Component(component.Id, component.Name, component.Description, systemId);
    }
  }

  private int IndexOfComponent(ItemId id)
  {
    int index = components.FindIndex(component => component.Id == id);
    if (index < 0)
    {
      throw new DomainRuleException($"There's no component with the ID \"{id}\".");
    }

    return index;
  }

  private void RequireComponentIsUnique(ItemId? ownId, ItemId id, string name)
  {
    ItemName.RequireValid(name);

    foreach (Component other in components)
    {
      if (other.Id == ownId)
      {
        continue;
      }

      if (other.Id == id)
      {
        throw new DomainRuleException($"Another component already has the ID \"{id}\".");
      }

      if (ItemName.IsSame(other.Name, name))
      {
        throw new DomainRuleException($"Another component is already named \"{other.Name}\".");
      }
    }
  }
}

