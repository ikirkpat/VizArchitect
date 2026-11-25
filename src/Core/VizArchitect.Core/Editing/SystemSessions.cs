using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Settings;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing;

/// <summary>
/// Starts and opens systems, handing back an <see cref="OpenSystem"/> to work on.
/// </summary>
public sealed class SystemSessions
{
  private readonly ISystemFolderStore store;
  private readonly ICodeLocationSettings codeLocationSettings;

  /// <summary>
  /// Creates the sessions with the store and settings every open system uses.
  /// </summary>
  public SystemSessions(ISystemFolderStore store, ICodeLocationSettings codeLocationSettings)
  {
    this.store = store;
    this.codeLocationSettings = codeLocationSettings;
  }

  /// <summary>
  /// Whether a new system can be saved in this folder: it must be empty or not exist yet.
  /// </summary>
  public FolderCheck CheckFolder(string folderPath) => store.CheckFolder(folderPath);

  /// <summary>
  /// Starts a new system. Nothing is written: the whole system is unsaved work until its first save.
  /// </summary>
  /// <exception cref="DomainRuleException">The ID or name isn't allowed.</exception>
  public OpenSystem CreateNew(string idText, string name, string? description)
  {
    ItemId id = ItemId.Parse(idText);
    SoftwareSystem system = new SoftwareSystem(id, name, description);

    OpenSystem openSystem = new OpenSystem(system, null, store, codeLocationSettings);
    openSystem.Apply(new CreateSystemChange());
    return openSystem;
  }

  /// <summary>
  /// Opens the system saved in a folder, with no unsaved work.
  /// </summary>
  /// <exception cref="SystemFolderException">The folder isn't a system folder or can't be read.</exception>
  public async Task<OpenSystem> Open(string folderPath)
  {
    SoftwareSystem system = await store.Load(folderPath);
    MachineCodeLocation? machineCodeLocation = await codeLocationSettings.Get(folderPath);
    return new OpenSystem(system, folderPath, store, codeLocationSettings, machineCodeLocation);
  }
}

