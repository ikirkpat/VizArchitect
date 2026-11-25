using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Settings;

/// <summary>
/// What this machine remembers about one system's code location.
/// </summary>
public sealed class MachineCodeLocation
{
  /// <summary>
  /// Creates the remembered settings.
  /// </summary>
  public MachineCodeLocation(string? path, CodeLocationSource? pickedSource)
  {
    Path = path;
    PickedSource = pickedSource;
  }

  /// <summary>
  /// The code location's full path on this machine, or null if only the shared one is set.
  /// </summary>
  public string? Path { get; }

  /// <summary>
  /// Which code location the user picked to use, or null if they never picked.
  /// </summary>
  public CodeLocationSource? PickedSource { get; }
}
