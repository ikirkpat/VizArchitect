using VizArchitect.Core.Editing;
using VizArchitect.Core.Settings;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;

namespace VizArchitect.App.Desktop.Startup;

/// <summary>
/// Stands in for the system folder store and machine settings until they're built, so the app can
/// start. Anything that would touch the disk says it isn't available yet.
/// </summary>
/// <remarks>
/// Replaced by <c>JsonSystemFolderStore</c> (task A4) and <c>JsonCodeLocationSettings</c> (task A6)
/// in spec 001's task list, then deleted.
/// </remarks>
public sealed class UnbuiltStorage : ISystemFolderStore, ICodeLocationSettings
{
  private const string NotBuiltMessage = "Saving and opening systems aren't built yet.";

  /// <inheritdoc />
  public FolderCheck CheckFolder(string folderPath) => FolderCheck.NotUsable(NotBuiltMessage);

  /// <inheritdoc />
  public Task<SoftwareSystem> Load(string folderPath) => throw new NotSupportedException(NotBuiltMessage);

  /// <inheritdoc />
  public Task Save(
    SoftwareSystem system,
    string folderPath,
    IReadOnlyCollection<ItemRef> filesToWrite,
    IReadOnlyCollection<ItemRef> filesToDelete)
  {
    throw new NotSupportedException(NotBuiltMessage);
  }

  /// <inheritdoc />
  public Task<MachineCodeLocation?> Get(string systemFolderPath) => Task.FromResult<MachineCodeLocation?>(null);

  /// <inheritdoc />
  public Task SetPath(string systemFolderPath, string absolutePath) => throw new NotSupportedException(NotBuiltMessage);

  /// <inheritdoc />
  public Task SetPickedSource(string systemFolderPath, CodeLocationSource source)
  {
    throw new NotSupportedException(NotBuiltMessage);
  }
}
