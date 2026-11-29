using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.Fakes;

/// <summary>
/// Starts and opens <see cref="FakeOpenSystem"/>s for the app's tests. Folders to open and folder
/// checks are queued by the test.
/// </summary>
public sealed class FakeSystemSessions : ISystemSessions
{
  /// <summary>The reason a blank name is refused.</summary>
  public const string BlankNameReason = "A name can't be blank.";

  private readonly Queue<FolderCheckDto> folderChecks = new Queue<FolderCheckDto>();
  private readonly Dictionary<string, FakeOpenSystem> systemsByFolder = new Dictionary<string, FakeOpenSystem>();
  private readonly List<FakeOpenSystem> created = new List<FakeOpenSystem>();
  private Exception? openFailure;

  /// <summary>
  /// Every system started with <see cref="CreateNew"/>, in order.
  /// </summary>
  public IReadOnlyList<FakeOpenSystem> Created => created;

  /// <summary>
  /// Queues the answer to the next folder check. With none queued, every folder is usable.
  /// </summary>
  public void AnswerFolderCheck(FolderCheckDto answer) => folderChecks.Enqueue(answer);

  /// <summary>
  /// Puts a saved system in a folder, for <see cref="Open"/> to hand back.
  /// </summary>
  public void PutSystem(string folderPath, FakeOpenSystem openSystem) => systemsByFolder[folderPath] = openSystem;

  /// <summary>
  /// Makes the next <see cref="Open"/> throw this exception.
  /// </summary>
  public void FailOpenWith(Exception exception) => openFailure = exception;

  /// <inheritdoc />
  public FolderCheckDto CheckFolder(string folderPath)
  {
    if (folderChecks.Count == 0)
    {
      return new FolderCheckDto(true, null);
    }

    return folderChecks.Dequeue();
  }

  /// <inheritdoc />
  public IOpenSystem CreateNew(string idText, string name, string? description)
  {
    ItemId id = ItemId.Parse(idText);
    if (string.IsNullOrWhiteSpace(name))
    {
      throw new DomainRuleException(BlankNameReason);
    }

    SystemDto system = new SystemDto(id, name, description, null, null, Array.Empty<ComponentDto>(), Array.Empty<IntegrationDto>(), Array.Empty<ExternalSystemDto>(), Array.Empty<ExternalPackageDto>(), CodeGrouping.Namespace);
    FakeOpenSystem openSystem = new FakeOpenSystem(system, null, true);
    created.Add(openSystem);
    return openSystem;
  }

  /// <inheritdoc />
  public Task<IOpenSystem> Open(string folderPath)
  {
    if (openFailure is not null)
    {
      Exception failure = openFailure;
      openFailure = null;
      throw failure;
    }

    IOpenSystem openSystem = systemsByFolder[folderPath];
    return Task.FromResult(openSystem);
  }
}
