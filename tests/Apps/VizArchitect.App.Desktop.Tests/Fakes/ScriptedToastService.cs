using VizArchitect.App.Desktop.Dialogs;

namespace VizArchitect.App.Desktop.Tests.Fakes;

/// <summary>
/// Records each toast instead of showing it.
/// </summary>
public sealed class ScriptedToastService : IToastService
{
  private readonly List<string> shown = new List<string>();

  /// <summary>Every toast shown, in order.</summary>
  public IReadOnlyList<string> Shown => shown;

  /// <inheritdoc />
  public void Show(string message) => shown.Add(message);
}
