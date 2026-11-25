using VizArchitect.Core.Settings;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Fakes;

/// <summary>
/// Keeps machine code location settings in memory, keyed by system folder path.
/// </summary>
public sealed class FakeCodeLocationSettings : ICodeLocationSettings
{
  private readonly Dictionary<string, MachineCodeLocation> settingsByFolder = new Dictionary<string, MachineCodeLocation>();

  /// <summary>
  /// The settings kept for each system folder.
  /// </summary>
  public IReadOnlyDictionary<string, MachineCodeLocation> SettingsByFolder => settingsByFolder;

  /// <inheritdoc />
  public Task<MachineCodeLocation?> Get(string systemFolderPath)
  {
    settingsByFolder.TryGetValue(systemFolderPath, out MachineCodeLocation? settings);
    return Task.FromResult(settings);
  }

  /// <inheritdoc />
  public Task SetPath(string systemFolderPath, string absolutePath)
  {
    CodeLocationSource? pickedSource = settingsByFolder.GetValueOrDefault(systemFolderPath)?.PickedSource;
    settingsByFolder[systemFolderPath] = new MachineCodeLocation(absolutePath, pickedSource);
    return Task.CompletedTask;
  }

  /// <inheritdoc />
  public Task SetPickedSource(string systemFolderPath, CodeLocationSource source)
  {
    string? path = settingsByFolder.GetValueOrDefault(systemFolderPath)?.Path;
    settingsByFolder[systemFolderPath] = new MachineCodeLocation(path, source);
    return Task.CompletedTask;
  }
}
