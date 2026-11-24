using VizArchitect.Core.Editing;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;

namespace VizArchitect.Core.Tests.Fakes;

/// <summary>
/// Records what each save was sent, and hands back whatever the test set up for checks and loads.
/// </summary>
public sealed class FakeSystemFolderStore : ISystemFolderStore
{
  private readonly List<SaveCall> saveCalls = new List<SaveCall>();
  private readonly Dictionary<string, SoftwareSystem> systemsByFolder = new Dictionary<string, SoftwareSystem>();

  /// <summary>
  /// Every save, in order.
  /// </summary>
  public IReadOnlyList<SaveCall> SaveCalls => saveCalls;

  /// <summary>
  /// What <see cref="CheckFolder"/> answers. Usable unless the test changes it.
  /// </summary>
  public FolderCheck FolderCheckAnswer { get; set; } = FolderCheck.Usable();

  /// <summary>
  /// When set, every save throws this.
  /// </summary>
  public Exception? SaveFailure { get; set; }

  /// <summary>
  /// Makes <see cref="Load"/> return this system for this folder.
  /// </summary>
  public void PutSystem(string folderPath, SoftwareSystem system) => systemsByFolder[folderPath] = system;

  /// <inheritdoc />
  public FolderCheck CheckFolder(string folderPath) => FolderCheckAnswer;

  /// <inheritdoc />
  public Task<SoftwareSystem> Load(string folderPath) => Task.FromResult(systemsByFolder[folderPath]);

  /// <inheritdoc />
  public Task Save(
    SoftwareSystem system,
    string folderPath,
    IReadOnlyCollection<ItemRef> filesToWrite,
    IReadOnlyCollection<ItemRef> filesToDelete)
  {
    if (SaveFailure is not null)
    {
      throw SaveFailure;
    }

    SaveCall call = new SaveCall(system, folderPath, filesToWrite.ToList(), filesToDelete.ToList());
    saveCalls.Add(call);
    return Task.CompletedTask;
  }

  /// <summary>
  /// What one save was sent.
  /// </summary>
  public sealed record SaveCall(
    SoftwareSystem System,
    string FolderPath,
    IReadOnlyList<ItemRef> FilesToWrite,
    IReadOnlyList<ItemRef> FilesToDelete);
}
