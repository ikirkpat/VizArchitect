namespace VizArchitect.Core.Planning;

/// <summary>
/// The names of the fields a plan entry can hold. An added item's entry holds all of its fields
/// but its ID, which is in the entry's item; a changed item's entry holds only the fields that
/// differ from the actual state.
/// </summary>
public static class PlanFields
{
  /// <summary>A new ID.</summary>
  public const string Id = "id";

  /// <summary>The name.</summary>
  public const string Name = "name";

  /// <summary>The description; a null value clears it.</summary>
  public const string Description = "description";

  /// <summary>A build unit's code path.</summary>
  public const string CodePath = "codePath";

  /// <summary>A build unit's language adapter's ID.</summary>
  public const string LanguageAdapterId = "languageAdapterId";

  /// <summary>A build unit's new component: the plan moves it.</summary>
  public const string ComponentId = "componentId";

  /// <summary>A code item's new parent: the plan moves it.</summary>
  public const string Parent = "parent";

  /// <summary>A code item's language label, such as «class».</summary>
  public const string KindLabel = "kindLabel";

  /// <summary>A package's version.</summary>
  public const string Version = "version";

  /// <summary>The package group a package is in, by ID; null for none.</summary>
  public const string GroupId = "groupId";

  /// <summary>Starts the name of each of a code item's detail fields, such as <c>detail.parameters</c>.</summary>
  public const string DetailPrefix = "detail.";
}
