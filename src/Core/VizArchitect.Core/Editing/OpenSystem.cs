using VizArchitect.Core.Settings;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;

namespace VizArchitect.Core.Editing;

/// <summary>
/// The system open in the app. Holds the system with every change already applied, plus the list
/// of changes made since the last save. Every change to the system goes through here.
/// </summary>
public sealed class OpenSystem
{
  private readonly List<ISystemChange> pendingChanges = new List<ISystemChange>();
  private readonly ISystemFolderStore store;
  private readonly ICodeLocationSettings codeLocationSettings;

  /// <summary>
  /// Opens a system.
  /// </summary>
  /// <param name="system">The system as it is now.</param>
  /// <param name="folderPath">Its system folder, or null if it has never been saved.</param>
  /// <param name="store">Writes the system folder when saving.</param>
  /// <param name="codeLocationSettings">This machine's code location settings.</param>
  public OpenSystem(
    SoftwareSystem system,
    string? folderPath,
    ISystemFolderStore store,
    ICodeLocationSettings codeLocationSettings)
  {
    System = system;
    FolderPath = folderPath;
    this.store = store;
    this.codeLocationSettings = codeLocationSettings;
  }

  /// <summary>
  /// Raised after anything about the open system changes, so screens can reload.
  /// </summary>
  public event EventHandler? Changed;

  /// <summary>
  /// The system, with every pending change already applied.
  /// </summary>
  public SoftwareSystem System { get; }

  /// <summary>
  /// The system folder, or null if the system has never been saved.
  /// </summary>
  public string? FolderPath { get; private set; }

  /// <summary>
  /// The changes made since the last save, oldest first.
  /// </summary>
  public IReadOnlyList<ISystemChange> PendingChanges => pendingChanges;

  /// <summary>
  /// Whether there is work that hasn't been saved.
  /// </summary>
  public bool HasUnsavedChanges => pendingChanges.Count > 0;

  /// <summary>
  /// Makes a change to the system and keeps it for the next save.
  /// </summary>
  /// <exception cref="DomainRuleException">The change would break a rule; nothing was changed.</exception>
  public void Apply(ISystemChange change)
  {
    change.ApplyTo(System);

    pendingChanges.Add(change);
    Changed?.Invoke(this, EventArgs.Empty);
  }
}
