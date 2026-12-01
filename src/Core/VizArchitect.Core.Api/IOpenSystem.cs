using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// The system being worked on, with its unsaved work. Every edit is kept here until
/// <see cref="Save"/>. Write methods return nothing: screens re-read <see cref="Current"/> when
/// <see cref="Changed"/> is raised.
/// </summary>
public interface IOpenSystem
{
  /// <summary>
  /// Raised after every edit, save and code location change.
  /// </summary>
  event EventHandler<OpenSystemChangedEventArgs>? Changed;

  /// <summary>
  /// Raised after the system was read again because another app saved to its folder, just after
  /// <see cref="Changed"/>. It happens only while there's no unsaved work. Raised on the thread
  /// that opened the system.
  /// </summary>
  event EventHandler? FolderChanged;

  /// <summary>
  /// The system as it is now, with every unsaved edit.
  /// </summary>
  SystemDto Current { get; }

  /// <summary>
  /// The system folder's full path, or null for a system never saved.
  /// </summary>
  string? FolderPath { get; }

  /// <summary>
  /// Whether there's work not saved yet.
  /// </summary>
  bool HasUnsavedChanges { get; }

  /// <summary>
  /// Who holds the edit lock, or null when nobody does. Re-read it when <see cref="Changed"/> is
  /// raised: it's raised when the holder changes.
  /// </summary>
  EditLockDto? EditLock { get; }

  /// <summary>
  /// Whether this open system can change the system: no other app that's still working holds the
  /// edit lock.
  /// </summary>
  bool CanEdit { get; }

  /// <summary>
  /// Where the system's code is on this machine (the code location in use), or null.
  /// </summary>
  string? CodeLocation { get; }

  /// <summary>
  /// Both code locations and which one is used.
  /// </summary>
  CodeLocationsDto CodeLocations { get; }

  /// <summary>
  /// The language adapters a build unit can use to read its code.
  /// </summary>
  IReadOnlyList<LanguageAdapterDto> LanguageAdapters { get; }

  /// <summary>
  /// The integration patterns of the built-in catalog, in catalog order: what lines can be labeled
  /// with.
  /// </summary>
  IReadOnlyList<IntegrationPatternDto> IntegrationPatterns { get; }

  /// <summary>
  /// Whether code is being generated now.
  /// </summary>
  bool IsGenerating { get; }

  /// <summary>
  /// What one code level of the map shows: Core works out which boxes show and how links roll up;
  /// the app draws what comes back.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no such component, build unit, package or node.</exception>
  CodeMapDto CodeMapFor(CodeMapRequest request);

  /// <summary>
  /// View → Find: the components, build units and code whose name has the search text in it, the
  /// level's own boxes first, then the items inside them, then, when asked, the rest of the system.
  /// External packages aren't searched. At most a few hundred items.
  /// </summary>
  IReadOnlyList<FoundItemDto> Find(FindRequest request);

  /// <summary>
  /// Sets how build units' code is grouped on the map: by namespace or by folder. It's unsaved work,
  /// saved with the system.
  /// </summary>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void SetCodeGrouping(CodeGrouping grouping);

  /// <summary>
  /// Turns a path the user typed or picked into a code path inside <see cref="CodeLocation"/>.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no code location, or the path is outside it.</exception>
  CodePath CodePathFor(string text);

  /// <summary>
  /// The source integration points every item of this kind has, in the order they're shown.
  /// </summary>
  IReadOnlyList<SourcePointDto> SourcePointsOn(ItemKind kind);

  /// <summary>
  /// What a link started from <paramref name="sourcePointId"/> on <paramref name="source"/> can
  /// reach: the pairs it can go through, and whether each other build unit in the component can be
  /// its target, and if not, why.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no such item or source point, or the point isn't on the item's kind.
  /// </exception>
  LinkTargetsDto LinkTargetsFor(LinkEndRef source, ItemId sourcePointId);

  /// <summary>
  /// Changes the system's ID, name and description.
  /// </summary>
  /// <exception cref="DomainRuleException">The name is blank.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void EditSystemDetails(ItemId id, string name, string? description);

  /// <summary>
  /// Adds a system the open system talks to.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// The name is blank, or the open system or another external system has the ID or name.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void AddExternalSystem(ItemId id, string name, string? description);

  /// <summary>
  /// Changes an external system's ID, name and description. Links to and from it follow a new ID.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no external system with <paramref name="currentId"/>, the name is blank, or the open
  /// system or another external system has the new ID or name.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void EditExternalSystem(ItemId currentId, ItemId id, string name, string? description);

  /// <summary>
  /// Removes an external system, with the links to and from it.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no external system with that ID.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void RemoveExternalSystem(ItemId id);

  /// <summary>
  /// Adds a component.
  /// </summary>
  /// <exception cref="DomainRuleException">The name is blank, or another component has the ID or name.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void AddComponent(ItemId id, string name, string? description);

  /// <summary>
  /// Changes a component's ID, name and description. Its build units stay with it.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no such component, the name is blank, or another component has the new ID or name.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void EditComponent(ItemId currentId, ItemId id, string name, string? description);

  /// <summary>
  /// Removes a component and its build units.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no such component.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void RemoveComponent(ItemId id);

  /// <summary>
  /// Adds a build unit to a component.
  /// </summary>
  /// <param name="componentId">The component to add it to.</param>
  /// <param name="id">The build unit's ID.</param>
  /// <param name="name">The build unit's name.</param>
  /// <param name="description">An optional description.</param>
  /// <param name="codePath">Where its code is, or null.</param>
  /// <param name="languageAdapterId">The language adapter that reads its code, or null for none.</param>
  /// <exception cref="DomainRuleException">
  /// There's no such component, the name is blank, another build unit in it has the ID or name, or
  /// there's no such language adapter.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void AddBuildUnit(
    ItemId componentId,
    ItemId id,
    string name,
    string? description,
    CodePath? codePath,
    ItemId? languageAdapterId);

  /// <summary>
  /// Changes a build unit's ID, name, description, code path and language adapter.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no such build unit, the name is blank, another build unit in the component has the
  /// new ID or name, or there's no such language adapter.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void EditBuildUnit(
    ItemId componentId,
    ItemId currentId,
    ItemId id,
    string name,
    string? description,
    CodePath? codePath,
    ItemId? languageAdapterId);

  /// <summary>
  /// Generates (or refreshes) these build units' code, then every build unit their code uses that
  /// has never been generated, adding the ones the system doesn't have yet. <see cref="Changed"/>
  /// is raised once, when it's done. A build unit whose code can't be read keeps what it had and
  /// gets a "code not found" reason (<see cref="BuildUnitDto.CodeProblem"/>); that isn't thrown.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no such build unit, or code is already being generated.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  Task GenerateCode(IReadOnlyList<BuildUnitRef> buildUnits);

  /// <summary>
  /// Refresh All: generates (or refreshes) every build unit that has a language adapter and a code
  /// path, and every build unit their code uses that has never been generated, then records when
  /// the system was refreshed (<see cref="SystemDto.LastRefreshedAt"/>). <see cref="Changed"/> is
  /// raised once, when it's done.
  /// </summary>
  /// <exception cref="DomainRuleException">Code is already being generated.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  Task RefreshAllCode();

  /// <summary>
  /// Removes a build unit from its component.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no such build unit.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void RemoveBuildUnit(ItemId componentId, ItemId id);

  /// <summary>
  /// Links two build units.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// A build unit is missing, both ends are the same build unit or in different components, a point
  /// or the pattern is unknown or doesn't pair the points, the link is already there, or it would
  /// make a loop.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void AddIntegration(IntegrationRef link);

  /// <summary>
  /// Removes a link between two build units.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no such link.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void RemoveIntegration(IntegrationRef link);

  /// <summary>
  /// Writes every unsaved edit to the system folder. A system never saved needs
  /// <paramref name="folderPath"/>, an empty or new folder.
  /// </summary>
  /// <exception cref="IOException">The folder can't be written.</exception>
  /// <exception cref="UnauthorizedAccessException">The folder can't be written.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  Task Save(string? folderPath);

  /// <summary>
  /// Keeps the code location on this machine only and uses it. Remembered right away; not unsaved
  /// work.
  /// </summary>
  /// <exception cref="IOException">This machine's settings file can't be written.</exception>
  Task SetMachineCodeLocation(string absolutePath);

  /// <summary>
  /// Shares the code location with the system, as a path relative to its folder, and uses it.
  /// </summary>
  /// <exception cref="DomainRuleException">The system has never been saved.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  Task SetSharedCodeLocation(string absolutePath);

  /// <summary>
  /// Picks which code location this machine uses when the system has both.
  /// </summary>
  /// <exception cref="IOException">This machine's settings file can't be written.</exception>
  Task PickCodeLocationSource(CodeLocationSource source);

  /// <summary>
  /// Take Over: ends another app's command-line session and takes the edit lock, so this app can
  /// edit. Raises <see cref="Changed"/>.
  /// </summary>
  /// <exception cref="DomainRuleException">The holder isn't a session: another app that's still working holds it.</exception>
  /// <exception cref="IOException">The lock file can't be written.</exception>
  void TakeOverEditLock();

  /// <summary>
  /// Closes the system: stops noticing outside changes and lets go of the edit lock, unless it was
  /// opened in a command-line session, which keeps the lock until <c>EndEditSession</c>. Unsaved
  /// work is dropped. Call it when the system is replaced or the app closes.
  /// </summary>
  void Close();
}
