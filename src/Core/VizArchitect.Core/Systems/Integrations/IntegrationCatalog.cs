using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems.Integrations;

/// <summary>
/// The integration patterns and points the product knows. <see cref="BuiltIn"/> is fixed in code
/// and never saved; links refer to its entries by ID.
/// </summary>
public sealed class IntegrationCatalog
{
  private const string PackageManagerName = "package manager";
  private const string SourceReferenceName = "source reference";
  private const string PackageName = "package";
  private const string SourceCodeName = "source code";
  private const string PackageReferenceName = "package reference";
  private const string SystemDependencyName = "system dependency";
  private const string SystemDependencyTargetName = "system dependency target";
  private const string CallsOutToName = "calls out to";
  private const string ReferenceName = "reference";
  private const string TargetName = "target";
  private const string CallsName = "calls";
  private const string DerivedName = "derived";
  private const string BaseName = "base";
  private const string InheritsName = "inherits";
  private const string TypePointName = "type";
  private const string InterfaceName = "interface";
  private const string ImplementsName = "implements";

  private readonly IReadOnlyList<SourceIntegrationPoint> sourcePoints;
  private readonly IReadOnlyList<TargetIntegrationPoint> targetPoints;
  private readonly IReadOnlyList<IntegrationPattern> patterns;

  private IntegrationCatalog(
    IReadOnlyList<SourceIntegrationPoint> sourcePoints,
    IReadOnlyList<TargetIntegrationPoint> targetPoints,
    IReadOnlyList<IntegrationPattern> patterns)
  {
    this.sourcePoints = sourcePoints;
    this.targetPoints = targetPoints;
    this.patterns = patterns;
  }

  /// <summary>The "package manager" source point's ID.</summary>
  public static ItemId PackageManagerId { get; } = ItemId.Parse("package-manager");

  /// <summary>The "source reference" source point's ID.</summary>
  public static ItemId SourceReferenceId { get; } = ItemId.Parse("source-reference");

  /// <summary>The "package" target point's ID.</summary>
  public static ItemId PackageId { get; } = ItemId.Parse("package");

  /// <summary>The "source code" target point's ID.</summary>
  public static ItemId SourceCodeId { get; } = ItemId.Parse("source-code");

  /// <summary>The "package reference" pattern's ID.</summary>
  public static ItemId PackageReferenceId { get; } = ItemId.Parse("package-reference");

  /// <summary>The "system dependency" source point's ID.</summary>
  public static ItemId SystemDependencyId { get; } = ItemId.Parse("system-dependency");

  /// <summary>The "system dependency target" target point's ID.</summary>
  public static ItemId SystemDependencyTargetId { get; } = ItemId.Parse("system-dependency-target");

  /// <summary>The "calls out to" pattern's ID.</summary>
  public static ItemId CallsOutToId { get; } = ItemId.Parse("calls-out-to");

  /// <summary>The "reference" source point's ID.</summary>
  public static ItemId ReferenceId { get; } = ItemId.Parse(ReferenceName);

  /// <summary>The "target" target point's ID.</summary>
  public static ItemId TargetId { get; } = ItemId.Parse(TargetName);

  /// <summary>The "calls" pattern's ID.</summary>
  public static ItemId CallsId { get; } = ItemId.Parse(CallsName);

  /// <summary>The "derived" source point's ID.</summary>
  public static ItemId DerivedId { get; } = ItemId.Parse(DerivedName);

  /// <summary>The "base" target point's ID.</summary>
  public static ItemId BaseId { get; } = ItemId.Parse(BaseName);

  /// <summary>The "inherits" pattern's ID.</summary>
  public static ItemId InheritsId { get; } = ItemId.Parse(InheritsName);

  /// <summary>The "type" source point's ID.</summary>
  public static ItemId TypePointId { get; } = ItemId.Parse(TypePointName);

  /// <summary>The "interface" target point's ID.</summary>
  public static ItemId InterfaceId { get; } = ItemId.Parse(InterfaceName);

  /// <summary>The "implements" pattern's ID.</summary>
  public static ItemId ImplementsId { get; } = ItemId.Parse(ImplementsName);

  /// <summary>
  /// The catalog that ships with the product. "Package reference" pairs package manager → package
  /// and source reference → source code, on build units, blocking loops. "Calls out to" pairs
  /// system dependency → system dependency target, on the open system and external systems, not
  /// blocking loops. Between types and members found in code: "calls" pairs reference → target, on
  /// types and members, not blocking loops; "inherits" pairs derived → base and "implements" pairs
  /// type → interface, both on types, blocking loops. Every point is automatic.
  /// </summary>
  public static IntegrationCatalog BuiltIn { get; } = MakeBuiltIn();

  /// <summary>
  /// Every pattern, in catalog order.
  /// </summary>
  public IReadOnlyList<IntegrationPattern> Patterns => patterns;

  /// <summary>
  /// The source points every item of this kind has automatically, in catalog order.
  /// </summary>
  public IReadOnlyList<SourceIntegrationPoint> SourcePointsOn(ItemKind kind)
  {
    return sourcePoints
      .Where(point => point.IsAutomatic && point.IsAllowedOn(kind))
      .ToList();
  }

  /// <summary>
  /// The source point with this ID.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no such source point.</exception>
  public SourceIntegrationPoint SourcePoint(ItemId id)
  {
    return sourcePoints.FirstOrDefault(point => point.Id == id)
      ?? throw new DomainRuleException($"There's no source integration point with the ID \"{id}\".");
  }

  /// <summary>
  /// The target point with this ID.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no such target point.</exception>
  public TargetIntegrationPoint TargetPoint(ItemId id)
  {
    return targetPoints.FirstOrDefault(point => point.Id == id)
      ?? throw new DomainRuleException($"There's no target integration point with the ID \"{id}\".");
  }

  /// <summary>
  /// The pattern with this ID.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no such pattern.</exception>
  public IntegrationPattern Pattern(ItemId id)
  {
    return patterns.FirstOrDefault(pattern => pattern.Id == id)
      ?? throw new DomainRuleException($"There's no integration pattern with the ID \"{id}\".");
  }

  /// <summary>
  /// Every pair, across all patterns, that starts at this source point, in catalog order.
  /// </summary>
  public IReadOnlyList<PatternPair> PairsFrom(ItemId sourcePointId)
  {
    List<PatternPair> pairs = new List<PatternPair>();
    foreach (IntegrationPattern pattern in patterns)
    {
      foreach (IntegrationPair pair in pattern.Pairs.Where(pair => pair.SourcePointId == sourcePointId))
      {
        pairs.Add(new PatternPair(pattern, pair));
      }
    }

    return pairs;
  }

  private static IntegrationCatalog MakeBuiltIn()
  {
    List<SourceIntegrationPoint> sourcePoints = new List<SourceIntegrationPoint>();
    List<TargetIntegrationPoint> targetPoints = new List<TargetIntegrationPoint>();
    List<IntegrationPattern> patterns = new List<IntegrationPattern>();

    AddPackageReference(sourcePoints, targetPoints, patterns);
    AddCallsOutTo(sourcePoints, targetPoints, patterns);
    AddCalls(sourcePoints, targetPoints, patterns);
    AddInherits(sourcePoints, targetPoints, patterns);
    AddImplements(sourcePoints, targetPoints, patterns);

    return new IntegrationCatalog(sourcePoints, targetPoints, patterns);
  }

  private static void AddPackageReference(
    List<SourceIntegrationPoint> sourcePoints,
    List<TargetIntegrationPoint> targetPoints,
    List<IntegrationPattern> patterns)
  {
    ItemKind[] onBuildUnits = { ItemKind.BuildUnit };
    bool isAutomatic = true;
    bool doesBlockLoops = true;

    sourcePoints.Add(new SourceIntegrationPoint(PackageManagerId, PackageManagerName, IntegrationIcon.Package, onBuildUnits, isAutomatic, doesBlockLoops));
    sourcePoints.Add(new SourceIntegrationPoint(SourceReferenceId, SourceReferenceName, IntegrationIcon.Package, onBuildUnits, isAutomatic, doesBlockLoops));
    targetPoints.Add(new TargetIntegrationPoint(PackageId, PackageName, IntegrationIcon.Package, onBuildUnits, isAutomatic));
    targetPoints.Add(new TargetIntegrationPoint(SourceCodeId, SourceCodeName, IntegrationIcon.Package, onBuildUnits, isAutomatic));

    IntegrationPair[] pairs =
    {
      new IntegrationPair(PackageManagerId, PackageId),
      new IntegrationPair(SourceReferenceId, SourceCodeId),
    };

    patterns.Add(new IntegrationPattern(PackageReferenceId, PackageReferenceName, pairs, doesBlockLoops, ArrowHeadStyle.Open));
  }

  private static void AddCallsOutTo(
    List<SourceIntegrationPoint> sourcePoints,
    List<TargetIntegrationPoint> targetPoints,
    List<IntegrationPattern> patterns)
  {
    ItemKind[] onSystems = { ItemKind.System, ItemKind.ExternalSystem };
    bool isAutomatic = true;
    bool doesBlockLoops = false;

    sourcePoints.Add(new SourceIntegrationPoint(SystemDependencyId, SystemDependencyName, IntegrationIcon.Arrow, onSystems, isAutomatic, doesBlockLoops));
    targetPoints.Add(new TargetIntegrationPoint(SystemDependencyTargetId, SystemDependencyTargetName, IntegrationIcon.Arrow, onSystems, isAutomatic));

    IntegrationPair[] pairs =
    {
      new IntegrationPair(SystemDependencyId, SystemDependencyTargetId),
    };

    patterns.Add(new IntegrationPattern(CallsOutToId, CallsOutToName, pairs, doesBlockLoops, ArrowHeadStyle.Open));
  }

  private static void AddCalls(
    List<SourceIntegrationPoint> sourcePoints,
    List<TargetIntegrationPoint> targetPoints,
    List<IntegrationPattern> patterns)
  {
    ItemKind[] onTypesAndMembers = { ItemKind.Type, ItemKind.Member };
    bool doesBlockLoops = false;

    AddCodePattern(
      new CodePatternShape(ReferenceId, ReferenceName, TargetId, TargetName, CallsId, CallsName),
      IntegrationIcon.Call,
      ArrowHeadStyle.Open,
      onTypesAndMembers,
      doesBlockLoops,
      sourcePoints,
      targetPoints,
      patterns);
  }

  private static void AddInherits(
    List<SourceIntegrationPoint> sourcePoints,
    List<TargetIntegrationPoint> targetPoints,
    List<IntegrationPattern> patterns)
  {
    ItemKind[] onTypes = { ItemKind.Type };
    bool doesBlockLoops = true;

    AddCodePattern(
      new CodePatternShape(DerivedId, DerivedName, BaseId, BaseName, InheritsId, InheritsName),
      IntegrationIcon.Inherits,
      ArrowHeadStyle.Hollow,
      onTypes,
      doesBlockLoops,
      sourcePoints,
      targetPoints,
      patterns);
  }

  private static void AddImplements(
    List<SourceIntegrationPoint> sourcePoints,
    List<TargetIntegrationPoint> targetPoints,
    List<IntegrationPattern> patterns)
  {
    ItemKind[] onTypes = { ItemKind.Type };
    bool doesBlockLoops = true;

    AddCodePattern(
      new CodePatternShape(TypePointId, TypePointName, InterfaceId, InterfaceName, ImplementsId, ImplementsName),
      IntegrationIcon.Implements,
      ArrowHeadStyle.Hollow,
      onTypes,
      doesBlockLoops,
      sourcePoints,
      targetPoints,
      patterns);
  }

  // Adds one pattern between code nodes with its single source → target pair; both points share
  // the pattern's icon and kinds, and are automatic.
  private static void AddCodePattern(
    CodePatternShape shape,
    IntegrationIcon icon,
    ArrowHeadStyle arrowHead,
    ItemKind[] kinds,
    bool doesBlockLoops,
    List<SourceIntegrationPoint> sourcePoints,
    List<TargetIntegrationPoint> targetPoints,
    List<IntegrationPattern> patterns)
  {
    bool isAutomatic = true;

    sourcePoints.Add(new SourceIntegrationPoint(shape.SourceId, shape.SourceName, icon, kinds, isAutomatic, doesBlockLoops));
    targetPoints.Add(new TargetIntegrationPoint(shape.TargetId, shape.TargetName, icon, kinds, isAutomatic));

    IntegrationPair[] pairs =
    {
      new IntegrationPair(shape.SourceId, shape.TargetId),
    };

    patterns.Add(new IntegrationPattern(shape.PatternId, shape.PatternName, pairs, doesBlockLoops, arrowHead));
  }

  private sealed record CodePatternShape(
    ItemId SourceId,
    string SourceName,
    ItemId TargetId,
    string TargetName,
    ItemId PatternId,
    string PatternName);
}
