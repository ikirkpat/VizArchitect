using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.Tests.Fakes;

/// <summary>
/// Open in Editor for tests that don't open code: does nothing.
/// </summary>
public static class NoCodeEditor
{
  /// <summary>Opens nothing.</summary>
  public static Task Open(CodeSpotDto spot) => Task.CompletedTask;
}
