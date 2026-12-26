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
  private const string ReferrerName = "referrer";
  private const string ReferencedName = "referenced";
  private const string ReferencesName = "references";
  private const string ReferencesCodeInName = "references code in";
  private const string ReferencesCodeInIdText = "references-code-in";
  private const string DependentRegionName = "dependent region";
  private const string NeededRegionName = "needed region";
  private const string DependsOnName = "depends on";
  private const string CallingRegionName = "calling region";
  private const string CalledRegionName = "called region";
  private const string ResultsInCallsToName = "results in calls to";

  private readonly IReadOnlyList<SourceIntegrationPoint> sourcePoints;
  private readonly IReadOnlyList<TargetIntegrationPoint> targetPoints;
  private readonly IReadOnlyList<IntegrationPattern> patterns;

  /// <summary>
  /// Creates a catalog of these points and patterns.
  /// </summary>
  /// <param name="sourcePoints">Every source point, in catalog order.</param>
  /// <param name="targetPoints">Every target point, in catalog order.</param>
  /// <param name="patterns">Every pattern, in catalog order.</param>
  /// <exception cref="InvalidOperationException">
  /// A pattern rolls up into one that isn't in the catalog, into itself, or into a chain that
  /// leads back to it.
  /// </exception>
  public IntegrationCatalog(
    IReadOnlyList<SourceIntegrationPoint> sourcePoints,
    IReadOnlyList<TargetIntegrationPoint> targetPoints,
    IReadOnlyList<IntegrationPattern> patterns)
  {
    this.sourcePoints = sourcePoints;
    this.targetPoints = targetPoints;
    this.patterns = patterns;

    foreach (IntegrationPattern pattern in patterns)
    {
      RequireRollUpChainEnds(pattern);
    }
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

  /// <summary>The "referrer" source point's ID.</summary>
  public static ItemId ReferrerId { get; } = ItemId.Parse(ReferrerName);

  /// <summary>The "referenced" target point's ID.</summary>
  public static ItemId ReferencedId { get; } = ItemId.Parse(ReferencedName);

  /// <summary>The "references" pattern's ID.</summary>
  public static ItemId ReferencesId { get; } = ItemId.Parse(ReferencesName);

  /// <summary>The "references code in" pattern's ID.</summary>
  public static ItemId ReferencesCodeInId { get; } = ItemId.Parse(ReferencesCodeInIdText);

  /// <summary>The "dependent region" source point's ID.</summary>
  public static ItemId DependentRegionId { get; } = ItemId.Parse("dependent-region");

  /// <summary>The "needed region" target point's ID.</summary>
  public static ItemId NeededRegionId { get; } = ItemId.Parse("needed-region");

  /// <summary>The "depends on" pattern's ID.</summary>
  public static ItemId DependsOnId { get; } = ItemId.Parse("depends-on");

  /// <summary>The "calling region" source point's ID.</summary>
  public static ItemId CallingRegionId { get; } = ItemId.Parse("calling-region");

  /// <summary>The "called region" target point's ID.</summary>
  public static ItemId CalledRegionId { get; } = ItemId.Parse("called-region");

  /// <summary>The "results in calls to" pattern's ID.</summary>
  public static ItemId ResultsInCallsToId { get; } = ItemId.Parse("results-in-calls-to");

  /// <summary>
  /// The catalog that ships with the product. "Package reference" pairs package manager → package
  /// and source reference → source code, on build units, blocking loops. "Calls out to" pairs
  /// system dependency → system dependency target, on the open system and external systems, not
  /// blocking loops. Between types and members found in code: "calls" pairs reference → target, on
  /// types and members, not blocking loops; "inherits" pairs derived → base and "implements" pairs
  /// type → interface, both on types, blocking loops. "References" pairs referrer → referenced, on
  /// every code item, build unit and external package, not blocking loops; it's roll-up only and
  /// needs a code end. Between regions: "depends on" pairs dependent region → needed region, blocking
  /// loops, and "results in calls to" pairs calling region → called region, not blocking them. Every
  /// point is automatic.
  /// </summary>
  public static IntegrationCatalog BuiltIn { get; } = MakeBuiltIn();

  /// <summary>
  /// Every pattern, in catalog order.
  /// </summary>
  public IReadOnlyList<IntegrationPattern> Patterns => patterns;

  /// <summary>
  /// The source points every item of this kind has automatically that a link can be made from, in
  /// catalog order. A point only roll-up-only patterns use is left out, since no link starts there.
  /// </summary>
  public IReadOnlyList<SourceIntegrationPoint> SourcePointsOn(ItemKind kind)
  {
    return sourcePoints
      .Where(point => point.IsAutomatic && point.IsAllowedOn(kind) && IsUsedByAnExplicitPattern(point))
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
  /// Whether a line of this pattern can join an item of one kind to an item of another: one of its
  /// pairs has its source point on the first kind and its target point on the second, and, when the
  /// pattern needs a code end, one of the two is a code item.
  /// </summary>
  public bool CanJoin(IntegrationPattern pattern, ItemKind fromKind, ItemKind toKind)
  {
    if (pattern.DoesNeedCodeEnd && !IsCodeKind(fromKind) && !IsCodeKind(toKind))
    {
      return false;
    }

    return pattern.Pairs.Any(pair => DoesPairJoin(pair, fromKind, toKind));
  }

  /// <summary>
  /// The pattern a link of this pattern rolls up into between two boxes of these kinds: the first
  /// pattern along its roll-up chain that can join them, or null when none can (or the pattern
  /// rolls up into nothing), for a plain line. Every pattern rolls up into "depends on" when either box is
  /// a region.
  /// </summary>
  public IntegrationPattern? RollUpFor(ItemId patternId, ItemKind fromKind, ItemKind toKind)
  {
    if (fromKind == ItemKind.Region || toKind == ItemKind.Region)
    {
      return Pattern(DependsOnId);
    }

    ItemId? next = Pattern(patternId).RollsUpInto;
    while (next is not null)
    {
      IntegrationPattern candidate = Pattern(next);
      if (CanJoin(candidate, fromKind, toKind))
      {
        return candidate;
      }

      next = candidate.RollsUpInto;
    }

    return null;
  }

  /// <summary>
  /// The pattern just below a line's pattern on a link's roll-up chain: the one the link's pattern
  /// rolls up through into the line's pattern. The link's own pattern when it rolls straight into
  /// the line's, or when the line is of the link's own pattern or of none.
  /// </summary>
  public ItemId StepBelow(ItemId linkPatternId, ItemId linePatternId)
  {
    ItemId below = linkPatternId;
    ItemId? next = Pattern(linkPatternId).RollsUpInto;
    while (next is not null)
    {
      if (next == linePatternId)
      {
        return below;
      }

      below = next;
      next = Pattern(next).RollsUpInto;
    }

    return linkPatternId;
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

  // Follows the pattern's roll-ups until one names nothing; each must be in the catalog, and none
  // may come round again.
  private void RequireRollUpChainEnds(IntegrationPattern pattern)
  {
    List<ItemId> seen = new List<ItemId> { pattern.Id };
    ItemId? next = pattern.RollsUpInto;
    while (next is not null)
    {
      if (seen.Contains(next))
      {
        throw new InvalidOperationException($"The pattern \"{pattern.Name}\" rolls up into a chain that leads back to \"{next}\".");
      }

      IntegrationPattern? rolledInto = patterns.FirstOrDefault(candidate => candidate.Id == next);
      if (rolledInto is null)
      {
        throw new InvalidOperationException($"The pattern \"{pattern.Name}\" rolls up into \"{next}\", which isn't in the catalog.");
      }

      seen.Add(next);
      next = rolledInto.RollsUpInto;
    }
  }

  private bool DoesPairJoin(IntegrationPair pair, ItemKind fromKind, ItemKind toKind)
  {
    bool isSourceAllowed = SourcePoint(pair.SourcePointId).IsAllowedOn(fromKind);
    bool isTargetAllowed = TargetPoint(pair.TargetPointId).IsAllowedOn(toKind);
    return isSourceAllowed && isTargetAllowed;
  }

  // A namespace, code folder, code file, type or member: something found inside a build unit's or
  // package's code.
  private static bool IsCodeKind(ItemKind kind)
  {
    switch (kind)
    {
      case ItemKind.Namespace:
      case ItemKind.CodeFolder:
      case ItemKind.CodeFile:
      case ItemKind.Type:
      case ItemKind.Member:
        return true;
      default:
        return false;
    }
  }

  private bool IsUsedByAnExplicitPattern(SourceIntegrationPoint point)
  {
    return patterns
      .Where(pattern => pattern.Origin == PatternOrigin.Explicit)
      .Any(pattern => pattern.Pairs.Any(pair => pair.SourcePointId == point.Id));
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
    AddReferences(sourcePoints, targetPoints, patterns);
    AddReferencesCodeIn(patterns);
    AddDependsOn(sourcePoints, targetPoints, patterns);
    AddResultsInCallsTo(sourcePoints, targetPoints, patterns);

    return new IntegrationCatalog(sourcePoints, targetPoints, patterns);
  }

  private static void AddPackageReference(
    List<SourceIntegrationPoint> sourcePoints,
    List<TargetIntegrationPoint> targetPoints,
    List<IntegrationPattern> patterns)
  {
    ItemKind[] onBuildUnits = { ItemKind.BuildUnit };
    ItemKind[] onBuildUnitsAndPackages = { ItemKind.BuildUnit, ItemKind.ExternalPackage, ItemKind.PackageGroup };
    bool isAutomatic = true;
    bool doesBlockLoops = true;

    sourcePoints.Add(new SourceIntegrationPoint(PackageManagerId, PackageManagerName, IntegrationIcon.Package, onBuildUnits, isAutomatic, doesBlockLoops));
    sourcePoints.Add(new SourceIntegrationPoint(SourceReferenceId, SourceReferenceName, IntegrationIcon.Package, onBuildUnits, isAutomatic, doesBlockLoops));
    targetPoints.Add(new TargetIntegrationPoint(PackageId, PackageName, IntegrationIcon.Package, onBuildUnitsAndPackages, isAutomatic));
    targetPoints.Add(new TargetIntegrationPoint(SourceCodeId, SourceCodeName, IntegrationIcon.Package, onBuildUnits, isAutomatic));

    IntegrationPair[] pairs =
    {
      new IntegrationPair(PackageManagerId, PackageId),
      new IntegrationPair(SourceReferenceId, SourceCodeId),
    };

    PatternRules rules = PatternRules.Explicit(ReferencesCodeInId);

    IntegrationPattern pattern = new IntegrationPattern(
      PackageReferenceId,
      PackageReferenceName,
      pairs,
      doesBlockLoops,
      ArrowHeadStyle.Open,
      rules.Origin,
      rules.DoesNeedCodeEnd,
      rules.RollsUpInto);

    patterns.Add(pattern);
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

    PatternRules rules = PatternRules.Explicit(null);

    IntegrationPattern pattern = new IntegrationPattern(
      CallsOutToId,
      CallsOutToName,
      pairs,
      doesBlockLoops,
      ArrowHeadStyle.Open,
      rules.Origin,
      rules.DoesNeedCodeEnd,
      rules.RollsUpInto);

    patterns.Add(pattern);
  }

  private static void AddCalls(
    List<SourceIntegrationPoint> sourcePoints,
    List<TargetIntegrationPoint> targetPoints,
    List<IntegrationPattern> patterns)
  {
    ItemKind[] onTypesAndMembers = { ItemKind.Type, ItemKind.Member };
    bool doesBlockLoops = false;
    PatternRules rules = PatternRules.Explicit(ReferencesId);

    AddOnePairPattern(
      new OnePairShape(ReferenceId, ReferenceName, TargetId, TargetName, CallsId, CallsName),
      IntegrationIcon.Call,
      ArrowHeadStyle.Open,
      onTypesAndMembers,
      doesBlockLoops,
      rules,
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
    PatternRules rules = PatternRules.Explicit(ReferencesId);

    AddOnePairPattern(
      new OnePairShape(DerivedId, DerivedName, BaseId, BaseName, InheritsId, InheritsName),
      IntegrationIcon.Inherits,
      ArrowHeadStyle.Hollow,
      onTypes,
      doesBlockLoops,
      rules,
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
    PatternRules rules = PatternRules.Explicit(ReferencesId);

    AddOnePairPattern(
      new OnePairShape(TypePointId, TypePointName, InterfaceId, InterfaceName, ImplementsId, ImplementsName),
      IntegrationIcon.Implements,
      ArrowHeadStyle.Hollow,
      onTypes,
      doesBlockLoops,
      rules,
      sourcePoints,
      targetPoints,
      patterns);
  }

  private static void AddReferences(
    List<SourceIntegrationPoint> sourcePoints,
    List<TargetIntegrationPoint> targetPoints,
    List<IntegrationPattern> patterns)
  {
    ItemKind[] onCodeBuildUnitsAndPackages =
    {
      ItemKind.Namespace,
      ItemKind.CodeFolder,
      ItemKind.CodeFile,
      ItemKind.Type,
      ItemKind.Member,
      ItemKind.BuildUnit,
      ItemKind.ExternalPackage,
      ItemKind.PackageGroup,
      ItemKind.Component,
    };

    bool doesBlockLoops = false;
    PatternRules rules = PatternRules.RollUpOnly(PackageReferenceId);

    AddOnePairPattern(
      new OnePairShape(ReferrerId, ReferrerName, ReferencedId, ReferencedName, ReferencesId, ReferencesName),
      IntegrationIcon.Arrow,
      ArrowHeadStyle.Open,
      onCodeBuildUnitsAndPackages,
      doesBlockLoops,
      rules,
      sourcePoints,
      targetPoints,
      patterns);
  }

  // "References code in" joins components, on the "referrer" and "referenced" points "references"
  // adds: package references roll up into it, so every code link between two components does.
  private static void AddReferencesCodeIn(List<IntegrationPattern> patterns)
  {
    IntegrationPair[] pairs =
    {
      new IntegrationPair(ReferrerId, ReferencedId),
    };

    bool doesBlockLoops = false;
    bool doesNeedCodeEnd = false;

    IntegrationPattern pattern = new IntegrationPattern(
      ReferencesCodeInId,
      ReferencesCodeInName,
      pairs,
      doesBlockLoops,
      ArrowHeadStyle.Open,
      PatternOrigin.RollUpOnly,
      doesNeedCodeEnd,
      null);

    patterns.Add(pattern);
  }

  private static void AddDependsOn(
    List<SourceIntegrationPoint> sourcePoints,
    List<TargetIntegrationPoint> targetPoints,
    List<IntegrationPattern> patterns)
  {
    ItemKind[] onRegions = { ItemKind.Region };
    bool doesBlockLoops = true;
    PatternRules rules = PatternRules.Explicit(null);

    AddOnePairPattern(
      new OnePairShape(DependentRegionId, DependentRegionName, NeededRegionId, NeededRegionName, DependsOnId, DependsOnName),
      IntegrationIcon.DependsOn,
      ArrowHeadStyle.Open,
      onRegions,
      doesBlockLoops,
      rules,
      sourcePoints,
      targetPoints,
      patterns);
  }

  private static void AddResultsInCallsTo(
    List<SourceIntegrationPoint> sourcePoints,
    List<TargetIntegrationPoint> targetPoints,
    List<IntegrationPattern> patterns)
  {
    ItemKind[] onRegions = { ItemKind.Region };
    bool doesBlockLoops = false;
    PatternRules rules = PatternRules.Explicit(null);

    AddOnePairPattern(
      new OnePairShape(CallingRegionId, CallingRegionName, CalledRegionId, CalledRegionName, ResultsInCallsToId, ResultsInCallsToName),
      IntegrationIcon.ResultsInCalls,
      ArrowHeadStyle.Open,
      onRegions,
      doesBlockLoops,
      rules,
      sourcePoints,
      targetPoints,
      patterns);
  }

  // Adds one pattern with its single source → target pair; both points share
  // the pattern's icon and kinds, and are automatic.
  private static void AddOnePairPattern(
    OnePairShape shape,
    IntegrationIcon icon,
    ArrowHeadStyle arrowHead,
    ItemKind[] kinds,
    bool doesBlockLoops,
    PatternRules rules,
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

    IntegrationPattern pattern = new IntegrationPattern(
      shape.PatternId,
      shape.PatternName,
      pairs,
      doesBlockLoops,
      arrowHead,
      rules.Origin,
      rules.DoesNeedCodeEnd,
      rules.RollsUpInto);

    patterns.Add(pattern);
  }

  // Where a pattern's links come from, whether it needs a code end, and what it rolls up into.
  private sealed record PatternRules(PatternOrigin Origin, bool DoesNeedCodeEnd, ItemId? RollsUpInto)
  {
    // A pattern whose links are made, with no code end needed.
    public static PatternRules Explicit(ItemId? rollsUpInto) => new PatternRules(PatternOrigin.Explicit, false, rollsUpInto);

    // A pattern whose links are never made, drawn only when others roll up, with a code end.
    public static PatternRules RollUpOnly(ItemId? rollsUpInto) => new PatternRules(PatternOrigin.RollUpOnly, true, rollsUpInto);
  }

  private sealed record OnePairShape(
    ItemId SourceId,
    string SourceName,
    ItemId TargetId,
    string TargetName,
    ItemId PatternId,
    string PatternName);
}
