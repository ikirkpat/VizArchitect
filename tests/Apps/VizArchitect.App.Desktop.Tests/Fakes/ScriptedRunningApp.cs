using VizArchitect.App.Desktop.Launching;

namespace VizArchitect.App.Desktop.Tests.Fakes;

/// <summary>
/// Stands in for the pipe to other launches: a test hands a plan file over when it likes.
/// </summary>
public sealed class ScriptedRunningApp : IRunningApp
{
  /// <inheritdoc />
  public event EventHandler<string>? FileHandedOver;

  /// <summary>
  /// Whether <see cref="Listen"/> was called.
  /// </summary>
  public bool IsListening { get; private set; }

  /// <summary>
  /// Raises <see cref="FileHandedOver"/>, as a later launch handing this file over would.
  /// </summary>
  public void HandOverFromAnotherLaunch(string filePath) => FileHandedOver?.Invoke(this, filePath);

  /// <summary>
  /// Never finds another app.
  /// </summary>
  public Task<bool> HandOver(string filePath) => Task.FromResult(false);

  /// <inheritdoc />
  public void Listen() => IsListening = true;
}
