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

  /// <summary>The region a node is placed in, by ID; null for none.</summary>
  public const string RegionId = "regionId";

  /// <summary>A region's shape, such as <c>Circle</c>; null for a sub-region.</summary>
  public const string Shape = "shape";

  /// <summary>Whether a region has a hollow middle: <c>true</c> or <c>false</c>.</summary>
  public const string Hollow = "hollow";

  /// <summary>A region's color, as <c>#RRGGBB</c>.</summary>
  public const string Color = "color";

  /// <summary>The region in a hollow region's middle, by ID; null for none.</summary>
  public const string Middle = "middle";

  /// <summary>Which one a sub-region was to be added to its parent; null for any other region.</summary>
  public const string SubRegionNumber = "subRegionNumber";

  /// <summary>The map level a region was last changed on, as <see cref="MapLevelText"/> writes it.</summary>
  public const string Home = "home";

  /// <summary>
  /// Starts the name of each field of a region's arrangement, <c>arrangement.&lt;part&gt;.&lt;level&gt;</c>, such as
  /// <c>arrangement.x.system</c>.
  /// </summary>
  public const string ArrangementPrefix = "arrangement.";

  /// <summary>Starts the name of a sub-region's place among its parent's on a level.</summary>
  public const string PlacePrefix = ArrangementPrefix + "place.";

  /// <summary>
  /// Starts the names of the fields that are saved and shown but don't count as a change: where a sub-region
  /// goes in the order, and where an empty region is drawn.
  /// </summary>
  public static readonly IReadOnlyList<string> NotChangePrefixes = new[] { PlacePrefix, Home };

  /// <summary>Whether a field counts as a change to its item: see <see cref="NotChangePrefixes"/>.</summary>
  public static bool IsChange(string field) => !NotChangePrefixes.Any(prefix => field.StartsWith(prefix, StringComparison.Ordinal));

  /// <summary>Starts the name of each of a code item's detail fields, such as <c>detail.parameters</c>.</summary>
  public const string DetailPrefix = "detail.";

  /// <summary>A flow step's kind, such as <c>Decision</c>.</summary>
  public const string StepKind = "stepKind";

  /// <summary>A decision's or loop's condition, or an exit's keyword.</summary>
  public const string Text = "text";

  /// <summary>The index of the parent step's branch a flow step is in: the plan moves it.</summary>
  public const string Branch = "branch";

  /// <summary>The key of the flow step a step comes right after, or null for first: the plan moves it.</summary>
  public const string After = "after";

  /// <summary>The key of the member a member use uses.</summary>
  public const string Uses = "uses";

  /// <summary>The kind of item a member use uses: a member or a type.</summary>
  public const string UsesKind = "usesKind";

  /// <summary>The component of the build unit holding the member a member use uses.</summary>
  public const string UsesComponentId = "usesComponentId";

  /// <summary>The build unit holding the member a member use uses.</summary>
  public const string UsesBuildUnitId = "usesBuildUnitId";

  /// <summary>The package holding the member a member use uses.</summary>
  public const string UsesPackage = "usesPackage";

  /// <summary>The component of a code item's new build unit: the plan moves it to another owner.</summary>
  public const string OwnerComponentId = "ownerComponentId";

  /// <summary>A code item's new build unit: the plan moves it to another owner.</summary>
  public const string OwnerBuildUnitId = "ownerBuildUnitId";

  /// <summary>A code item's new package, by key: the plan moves it to another owner.</summary>
  public const string OwnerPackage = "ownerPackage";

  /// <summary>The fields naming a code item's new build unit or package: any of them moves it there.</summary>
  public static readonly IReadOnlyList<string> OwnerFields = new[] { OwnerComponentId, OwnerBuildUnitId, OwnerPackage };

  /// <summary>The kind of the moved code item a link entry came with.</summary>
  public const string FollowsKind = "followsKind";

  /// <summary>The component of the build unit holding the moved code item a link entry came with.</summary>
  public const string FollowsComponentId = "followsComponentId";

  /// <summary>The build unit holding the moved code item a link entry came with.</summary>
  public const string FollowsBuildUnitId = "followsBuildUnitId";

  /// <summary>The package holding the moved code item a link entry came with.</summary>
  public const string FollowsPackage = "followsPackage";

  /// <summary>The key of the moved code item a link entry came with.</summary>
  public const string FollowsKey = "followsKey";
}
