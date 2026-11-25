using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.Fakes;

/// <summary>
/// An open system kept in memory for the app's tests. Edits change <see cref="Current"/> and raise
/// <see cref="Changed"/> as Core does, but check none of Core's rules: a test that needs a rule to
/// break says so with <see cref="FailNextWith"/>. Every call is recorded in <see cref="Calls"/>.
/// </summary>
public sealed class FakeOpenSystem : IOpenSystem
{
  /// <summary>The reason sharing is refused before the first save.</summary>
  public const string SaveBeforeSharingReason = "Save the system first.";

  /// <summary>The reason a code path is refused with no code location.</summary>
  public const string NoCodeLocationReason = "Set the system's code location first.";

  private readonly List<string> calls = new List<string>();
  private string? nextFailure;
  private Exception? saveFailure;
  private string? machinePath;
  private string? sharedPath;
  private CodeLocationSource? pickedSource;

  /// <summary>
  /// Creates an open system as it would be after starting or opening it.
  /// </summary>
  /// <param name="current">The system.</param>
  /// <param name="folderPath">Its folder, or null if never saved.</param>
  /// <param name="hasUnsavedChanges">Whether it starts with unsaved work.</param>
  public FakeOpenSystem(SystemDto current, string? folderPath, bool hasUnsavedChanges)
  {
    Current = current;
    FolderPath = folderPath;
    HasUnsavedChanges = hasUnsavedChanges;
  }

  /// <inheritdoc />
  public event EventHandler<OpenSystemChangedEventArgs>? Changed;

  /// <inheritdoc />
  public SystemDto Current { get; private set; }

  /// <inheritdoc />
  public string? FolderPath { get; private set; }

  /// <inheritdoc />
  public bool HasUnsavedChanges { get; private set; }

  /// <inheritdoc />
  public string? CodeLocation
  {
    get
    {
      if (pickedSource == CodeLocationSource.Shared && sharedPath is not null && FolderPath is not null)
      {
        return Path.GetFullPath(Path.Combine(FolderPath, sharedPath));
      }

      return machinePath ?? SharedCodeLocationPath();
    }
  }

  /// <inheritdoc />
  public CodeLocationsDto CodeLocations
  {
    get
    {
      string? cannotShareReason = FolderPath is null ? SaveBeforeSharingReason : null;
      return new CodeLocationsDto(machinePath, sharedPath, pickedSource, cannotShareReason);
    }
  }

  /// <summary>
  /// The name of every method called on the open system, in order.
  /// </summary>
  public IReadOnlyList<string> Calls => calls;

  /// <summary>
  /// The folder the last save went to, or null if there's been no save.
  /// </summary>
  public string? SavedTo { get; private set; }

  /// <summary>
  /// A system with no components, never saved, as File → New system leaves it.
  /// </summary>
  public static FakeOpenSystem NewSystem(string id = "shop", string name = "Shop")
  {
    SystemDto system = new SystemDto(ItemId.Parse(id), name, null, null, null, Array.Empty<ComponentDto>());
    return new FakeOpenSystem(system, null, true);
  }

  /// <summary>
  /// Sets the code locations the system starts with, as if they'd been set before the test. Raises
  /// nothing and records no call.
  /// </summary>
  public void StartWithCodeLocations(string? machinePath, string? sharedPath, CodeLocationSource? pickedSource)
  {
    this.machinePath = machinePath;
    this.sharedPath = sharedPath;
    this.pickedSource = pickedSource;
    Current = Current with { SharedCodeLocation = sharedPath };
  }

  /// <summary>
  /// Makes the next edit throw a <see cref="DomainRuleException"/> with this message, as Core does
  /// when a rule breaks. Nothing changes.
  /// </summary>
  public void FailNextWith(string message) => nextFailure = message;

  /// <summary>
  /// Makes the next save throw this exception. The unsaved work stays.
  /// </summary>
  public void FailSaveWith(Exception exception) => saveFailure = exception;

  /// <inheritdoc />
  public CodePath CodePathFor(string text)
  {
    Record(nameof(CodePathFor));
    string? codeLocation = CodeLocation;
    if (codeLocation is null)
    {
      throw new DomainRuleException(NoCodeLocationReason);
    }

    string trimmed = text.Trim();
    if (!Path.IsPathRooted(trimmed))
    {
      return CodePath.Parse(trimmed);
    }

    return CodePath.Parse(Path.GetRelativePath(codeLocation, trimmed));
  }

  /// <inheritdoc />
  public void EditSystemDetails(ItemId id, string name, string? description)
  {
    Edit(nameof(EditSystemDetails));
    Current = Current with { Id = id, Name = name, Description = description };
    MarkChanged(null);
  }

  /// <inheritdoc />
  public void AddComponent(ItemId id, string name, string? description)
  {
    Edit(nameof(AddComponent));
    ComponentDto component = new ComponentDto(id, name, description, Array.Empty<BuildUnitDto>());
    Current = Current with { Components = Current.Components.Append(component).ToList() };
    MarkChanged(null);
  }

  /// <inheritdoc />
  public void EditComponent(ItemId currentId, ItemId id, string name, string? description)
  {
    Edit(nameof(EditComponent));
    List<ComponentDto> components = Current.Components
      .Select(component => component.Id == currentId ? Renamed(component, id, name, description) : component)
      .ToList();

    Current = Current with { Components = components };
    MarkChanged(IdChange(ItemKind.Component, null, currentId, id));
  }

  /// <inheritdoc />
  public void RemoveComponent(ItemId id)
  {
    Edit(nameof(RemoveComponent));
    Current = Current with { Components = Current.Components.Where(component => component.Id != id).ToList() };
    MarkChanged(null);
  }

  /// <inheritdoc />
  public void AddBuildUnit(ItemId componentId, ItemId id, string name, string? description, CodePath? codePath)
  {
    Edit(nameof(AddBuildUnit));
    BuildUnitDto buildUnit = new BuildUnitDto(id, name, description, codePath, componentId);
    ReplaceBuildUnits(componentId, buildUnits => buildUnits.Append(buildUnit));
    MarkChanged(null);
  }

  /// <inheritdoc />
  public void EditBuildUnit(
    ItemId componentId,
    ItemId currentId,
    ItemId id,
    string name,
    string? description,
    CodePath? codePath)
  {
    Edit(nameof(EditBuildUnit));
    BuildUnitDto edited = new BuildUnitDto(id, name, description, codePath, componentId);
    ReplaceBuildUnits(componentId, buildUnits => buildUnits.Select(unit => unit.Id == currentId ? edited : unit));
    MarkChanged(IdChange(ItemKind.BuildUnit, componentId, currentId, id));
  }

  /// <inheritdoc />
  public void RemoveBuildUnit(ItemId componentId, ItemId id)
  {
    Edit(nameof(RemoveBuildUnit));
    ReplaceBuildUnits(componentId, buildUnits => buildUnits.Where(unit => unit.Id != id));
    MarkChanged(null);
  }

  /// <inheritdoc />
  public Task Save(string? folderPath)
  {
    Record(nameof(Save));
    if (saveFailure is not null)
    {
      Exception failure = saveFailure;
      saveFailure = null;
      throw failure;
    }

    FolderPath ??= folderPath;
    SavedTo = FolderPath;
    HasUnsavedChanges = false;
    Changed?.Invoke(this, new OpenSystemChangedEventArgs(null));
    return Task.CompletedTask;
  }

  /// <inheritdoc />
  public Task SetMachineCodeLocation(string absolutePath)
  {
    Record(nameof(SetMachineCodeLocation));
    machinePath = absolutePath;
    pickedSource = CodeLocationSource.Machine;
    Changed?.Invoke(this, new OpenSystemChangedEventArgs(null));
    return Task.CompletedTask;
  }

  /// <inheritdoc />
  public Task SetSharedCodeLocation(string absolutePath)
  {
    Record(nameof(SetSharedCodeLocation));
    if (FolderPath is null)
    {
      throw new DomainRuleException(SaveBeforeSharingReason);
    }

    sharedPath = Path.GetRelativePath(FolderPath, absolutePath);
    pickedSource = CodeLocationSource.Shared;
    Current = Current with { SharedCodeLocation = sharedPath };
    MarkChanged(null);
    return Task.CompletedTask;
  }

  /// <inheritdoc />
  public Task PickCodeLocationSource(CodeLocationSource source)
  {
    Record(nameof(PickCodeLocationSource));
    pickedSource = source;
    Changed?.Invoke(this, new OpenSystemChangedEventArgs(null));
    return Task.CompletedTask;
  }

  private static ComponentDto Renamed(ComponentDto component, ItemId id, string name, string? description)
  {
    List<BuildUnitDto> buildUnits = component.BuildUnits.Select(unit => unit with { ComponentId = id }).ToList();
    return new ComponentDto(id, name, description, buildUnits);
  }

  private static ItemIdChange? IdChange(ItemKind kind, ItemId? componentId, ItemId previousId, ItemId id)
  {
    if (previousId == id)
    {
      return null;
    }

    return new ItemIdChange(kind, componentId, previousId, id);
  }

  private string? SharedCodeLocationPath()
  {
    if (sharedPath is null || FolderPath is null)
    {
      return null;
    }

    return Path.GetFullPath(Path.Combine(FolderPath, sharedPath));
  }

  private void ReplaceBuildUnits(ItemId componentId, Func<IEnumerable<BuildUnitDto>, IEnumerable<BuildUnitDto>> change)
  {
    List<ComponentDto> components = Current.Components
      .Select(component => component.Id == componentId ? component with { BuildUnits = change(component.BuildUnits).ToList() } : component)
      .ToList();

    Current = Current with { Components = components };
  }

  private void Edit(string methodName)
  {
    Record(methodName);
    if (nextFailure is null)
    {
      return;
    }

    string message = nextFailure;
    nextFailure = null;
    throw new DomainRuleException(message);
  }

  private void Record(string methodName) => calls.Add(methodName);

  private void MarkChanged(ItemIdChange? idChange)
  {
    HasUnsavedChanges = true;
    Changed?.Invoke(this, new OpenSystemChangedEventArgs(idChange));
  }
}
