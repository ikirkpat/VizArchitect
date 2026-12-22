using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Sets where the system's code artifacts are saved: on this machine only, in the given folder, or
/// in the system's files. The next save writes the system file if the choice changed, and puts the
/// code artifacts in their new place. Always a change to the system itself, never to a plan.
/// </summary>
public sealed class SetCodeArtifactsPlaceChange : ISystemChange
{
  /// <summary>
  /// Why This machine only needs a folder.
  /// </summary>
  public const string MachineFolderNeededReason = "Code artifacts kept on this machine only need a folder: give its full path.";

  private readonly CodeArtifactsStorage storage;
  private List<ItemRef> filesToWrite = new List<ItemRef>();

  /// <summary>
  /// Creates the change.
  /// </summary>
  /// <param name="storage">Where the code artifacts are saved.</param>
  /// <param name="machineFolder">
  /// The folder on this machine, as a full path, for This machine only; ignored for This system's
  /// files.
  /// </param>
  /// <exception cref="DomainRuleException">This machine only without a full folder path.</exception>
  public SetCodeArtifactsPlaceChange(CodeArtifactsStorage storage, string? machineFolder)
  {
    bool isMachine = storage == CodeArtifactsStorage.Machine;
    bool hasFullPath = !string.IsNullOrWhiteSpace(machineFolder) && Path.IsPathFullyQualified(machineFolder);
    if (isMachine && !hasFullPath)
    {
      throw new DomainRuleException(MachineFolderNeededReason);
    }

    this.storage = storage;
    MachineFolder = isMachine ? Path.GetFullPath(machineFolder!) : null;
  }

  /// <summary>
  /// The folder on this machine the code artifacts go in, or null for This system's files.
  /// </summary>
  public string? MachineFolder { get; }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite => filesToWrite;

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete { get; } = Array.Empty<ItemRef>();

  /// <inheritdoc />
  public ChangeSummary? Summary { get; private set; }

  /// <inheritdoc />
  public void ApplyTo(SoftwareSystem system)
  {
    filesToWrite = new List<ItemRef>();
    if (system.CodeArtifactsStorage != storage)
    {
      system.SetCodeArtifactsStorage(storage);
      filesToWrite.Add(ItemRef.TheSystem);
    }

    Summary = ChangeSummary.ForOne(ChangeAction.Edited, ItemKind.System, system.Name);
  }
}
