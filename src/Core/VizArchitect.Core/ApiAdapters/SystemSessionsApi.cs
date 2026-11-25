using VizArchitect.Core.Api;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Storage;

namespace VizArchitect.Core.ApiAdapters;

/// <summary>
/// <see cref="ISystemSessions"/> over Core's <see cref="SystemSessions"/>: each system it starts or
/// opens is handed back as an <see cref="OpenSystemApi"/>.
/// </summary>
public sealed class SystemSessionsApi : ISystemSessions
{
  private readonly SystemSessions sessions;

  /// <summary>
  /// Wraps Core's sessions.
  /// </summary>
  public SystemSessionsApi(SystemSessions sessions)
  {
    this.sessions = sessions;
  }

  /// <inheritdoc />
  public FolderCheckDto CheckFolder(string folderPath)
  {
    FolderCheck check = sessions.CheckFolder(folderPath);
    return new FolderCheckDto(check.IsUsable, check.Reason);
  }

  /// <inheritdoc />
  public IOpenSystem CreateNew(string idText, string name, string? description)
  {
    OpenSystem openSystem = sessions.CreateNew(idText, name, description);
    return new OpenSystemApi(openSystem);
  }

  /// <inheritdoc />
  public async Task<IOpenSystem> Open(string folderPath)
  {
    OpenSystem openSystem = await sessions.Open(folderPath);
    return new OpenSystemApi(openSystem);
  }
}
