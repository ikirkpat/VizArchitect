using VizArchitect.Core.Settings;

namespace VizArchitect.Core.Tests.Fakes;

/// <summary>
/// Keeps this machine's recent plans in memory, newest first, without a limit.
/// </summary>
public sealed class FakeRecentPlans : IRecentPlans
{
  private readonly Dictionary<string, List<string>> planFilesBySystem = new Dictionary<string, List<string>>();

  /// <inheritdoc />
  public Task<IReadOnlyList<string>> For(string systemFilePath)
  {
    IReadOnlyList<string> planFiles = PlanFilesOf(systemFilePath).ToList();
    return Task.FromResult(planFiles);
  }

  /// <inheritdoc />
  public Task Note(string systemFilePath, string planFilePath)
  {
    List<string> planFiles = PlanFilesOf(systemFilePath);
    planFiles.Remove(planFilePath);
    planFiles.Insert(0, planFilePath);
    return Task.CompletedTask;
  }

  /// <inheritdoc />
  public Task Forget(string systemFilePath, string planFilePath)
  {
    PlanFilesOf(systemFilePath).Remove(planFilePath);
    return Task.CompletedTask;
  }

  private List<string> PlanFilesOf(string systemFilePath)
  {
    if (!planFilesBySystem.TryGetValue(systemFilePath, out List<string>? planFiles))
    {
      planFiles = new List<string>();
      planFilesBySystem[systemFilePath] = planFiles;
    }

    return planFiles;
  }
}
