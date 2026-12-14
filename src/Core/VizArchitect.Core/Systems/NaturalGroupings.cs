using VizArchitect.CodePort;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// How each language groups its own code, from its adapter: by namespace for C#. A build unit's
/// code is grouped by its language's way; a package's, or code whose language isn't known, by
/// namespace.
/// </summary>
public sealed class NaturalGroupings
{
  private readonly Dictionary<ItemId, CodeGrouping> groupingByAdapterId;

  /// <summary>
  /// Takes each language's grouping from its adapter.
  /// </summary>
  /// <param name="codeAdapters">The language adapters the app was given.</param>
  public NaturalGroupings(IEnumerable<ICodeAdapter> codeAdapters)
  {
    groupingByAdapterId = codeAdapters.ToDictionary(adapter => adapter.Id, adapter => adapter.NaturalGrouping);
  }

  /// <summary>
  /// How the code of this owner is grouped by its language: its build unit's language's way, and
  /// by namespace for anything else.
  /// </summary>
  public CodeGrouping For(SoftwareSystem system, CodeOwner owner)
  {
    if (owner.ComponentId is not ItemId componentId || owner.BuildUnitId is not ItemId buildUnitId)
    {
      return CodeGrouping.Namespace;
    }

    BuildUnit buildUnit = system.BuildUnitWithId(componentId, buildUnitId);
    return Of(buildUnit);
  }

  /// <summary>
  /// How this build unit's code is grouped by its language, by namespace if its language isn't known.
  /// </summary>
  public CodeGrouping Of(BuildUnit buildUnit)
  {
    if (buildUnit.LanguageAdapterId is not ItemId adapterId)
    {
      return CodeGrouping.Namespace;
    }

    bool isKnownLanguage = groupingByAdapterId.TryGetValue(adapterId, out CodeGrouping grouping);
    if (!isKnownLanguage)
    {
      return CodeGrouping.Namespace;
    }

    return grouping;
  }
}
