using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// A build unit that generating adds, because code it read uses a project no build unit has.
/// </summary>
/// <param name="ComponentId">The component to add it to: the one of the build unit that uses it.</param>
/// <param name="Id">Its ID, free in that component.</param>
/// <param name="Name">Its name, free in that component.</param>
/// <param name="CodePath">Its project's code path.</param>
/// <param name="LanguageAdapterId">The language adapter that reads it.</param>
public sealed record PlannedBuildUnit(
  ItemId ComponentId,
  ItemId Id,
  string Name,
  CodePath CodePath,
  ItemId LanguageAdapterId);
