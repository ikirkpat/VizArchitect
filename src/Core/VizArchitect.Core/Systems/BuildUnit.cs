using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// A part of a component that stands for one unit of code the language builds, such as a .NET
/// project. Added by hand and shown as a box on its component's level of the map.
/// </summary>
public sealed class BuildUnit
{
  /// <summary>
  /// Creates a build unit owned by the component with the given ID.
  /// </summary>
  /// <param name="id">The build unit's ID.</param>
  /// <param name="name">The build unit's name.</param>
  /// <param name="description">An optional description.</param>
  /// <param name="codePath">Where its code is, or null.</param>
  /// <param name="componentId">The ID of the component that owns it.</param>
  /// <param name="languageAdapterId">The ID of the language adapter that reads its code, or null.</param>
  /// <param name="code">Its generated contents, or null if generating was never tried.</param>
  public BuildUnit(
    ItemId id,
    string name,
    string? description,
    CodePath? codePath,
    ItemId componentId,
    ItemId? languageAdapterId = null,
    BuildUnitCode? code = null)
  {
    Id = id;
    Name = name;
    Description = description;
    CodePath = codePath;
    ComponentId = componentId;
    LanguageAdapterId = languageAdapterId;
    Code = code;
  }

  /// <summary>
  /// The build unit's ID, unique within its component.
  /// </summary>
  public ItemId Id { get; }

  /// <summary>
  /// The build unit's name, unique within its component ignoring capital letters.
  /// </summary>
  public string Name { get; }

  /// <summary>
  /// An optional description.
  /// </summary>
  public string? Description { get; }

  /// <summary>
  /// Where its code is, inside the system's code location. Null when it hasn't been set.
  /// </summary>
  public CodePath? CodePath { get; }

  /// <summary>
  /// The ID of the component that owns the build unit.
  /// </summary>
  public ItemId ComponentId { get; }

  /// <summary>
  /// The ID of the language adapter that reads its code. Null when none is picked.
  /// </summary>
  public ItemId? LanguageAdapterId { get; }

  /// <summary>
  /// Its generated contents. Null when generating was never tried.
  /// </summary>
  public BuildUnitCode? Code { get; }

  /// <summary>
  /// A copy of the build unit with other generated contents.
  /// </summary>
  public BuildUnit WithCode(BuildUnitCode? code)
  {
    return new BuildUnit(Id, Name, Description, CodePath, ComponentId, LanguageAdapterId, code);
  }
}
