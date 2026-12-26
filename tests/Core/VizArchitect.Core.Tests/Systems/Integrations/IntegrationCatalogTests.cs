using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems.Integrations;

public class IntegrationCatalogTests
{
  [Fact]
  public void BuiltIn_RollsUpInto_CodeIntoReferences_IntoPackageReference_IntoReferencesCodeIn_OthersNone()
  {
    // Given
    IntegrationCatalog catalog = IntegrationCatalog.BuiltIn;

    // When
    ItemId? calls = catalog.Pattern(IntegrationCatalog.CallsId).RollsUpInto;
    ItemId? inherits = catalog.Pattern(IntegrationCatalog.InheritsId).RollsUpInto;
    ItemId? implements = catalog.Pattern(IntegrationCatalog.ImplementsId).RollsUpInto;
    ItemId? references = catalog.Pattern(IntegrationCatalog.ReferencesId).RollsUpInto;
    ItemId? packageReference = catalog.Pattern(IntegrationCatalog.PackageReferenceId).RollsUpInto;
    ItemId? callsOutTo = catalog.Pattern(IntegrationCatalog.CallsOutToId).RollsUpInto;
    ItemId? referencesCodeIn = catalog.Pattern(IntegrationCatalog.ReferencesCodeInId).RollsUpInto;

    // Then
    Assert.Equal(IntegrationCatalog.ReferencesId, calls);
    Assert.Equal(IntegrationCatalog.ReferencesId, inherits);
    Assert.Equal(IntegrationCatalog.ReferencesId, implements);
    Assert.Equal(IntegrationCatalog.PackageReferenceId, references);
    Assert.Equal(IntegrationCatalog.ReferencesCodeInId, packageReference);
    Assert.Null(referencesCodeIn);
    Assert.Null(callsOutTo);
  }

  [Fact]
  public void New_RollUpChainThatLoops_Throws()
  {
    // Given
    IntegrationPattern first = PatternRollingUpInto("first", "second");
    IntegrationPattern second = PatternRollingUpInto("second", "first");

    // When
    Exception? thrown = Record.Exception(() => CatalogOf(first, second));

    // Then
    Assert.IsType<InvalidOperationException>(thrown);
  }

  [Fact]
  public void New_RollUpIntoAMissingPattern_Throws()
  {
    // Given
    IntegrationPattern pattern = PatternRollingUpInto("first", "missing");

    // When
    Exception? thrown = Record.Exception(() => CatalogOf(pattern));

    // Then
    Assert.IsType<InvalidOperationException>(thrown);
  }

  [Fact]
  public void New_RollUpIntoItself_Throws()
  {
    // Given
    IntegrationPattern pattern = PatternRollingUpInto("first", "first");

    // When
    Exception? thrown = Record.Exception(() => CatalogOf(pattern));

    // Then
    Assert.IsType<InvalidOperationException>(thrown);
  }

  [Fact]
  public void BuiltIn_References_PairsReferrerToReferenced_IsRollUpOnly_NeedsACodeEnd_DoesNotBlockLoops()
  {
    // Given
    IntegrationCatalog catalog = IntegrationCatalog.BuiltIn;

    // When
    IntegrationPattern pattern = catalog.Pattern(IntegrationCatalog.ReferencesId);

    // Then
    Assert.Equal("references", pattern.Name);
    Assert.Equal(PatternOrigin.RollUpOnly, pattern.Origin);
    Assert.True(pattern.DoesNeedCodeEnd);
    Assert.False(pattern.DoesBlockLoops);
    Assert.Equal(ArrowHeadStyle.Open, pattern.ArrowHead);
    IntegrationPair pair = Assert.Single(pattern.Pairs);
    Assert.Equal(IntegrationCatalog.ReferrerId, pair.SourcePointId);
    Assert.Equal(IntegrationCatalog.ReferencedId, pair.TargetPointId);
  }

  [Theory]
  [InlineData(ItemKind.Namespace)]
  [InlineData(ItemKind.CodeFolder)]
  [InlineData(ItemKind.CodeFile)]
  [InlineData(ItemKind.Type)]
  [InlineData(ItemKind.Member)]
  [InlineData(ItemKind.BuildUnit)]
  [InlineData(ItemKind.ExternalPackage)]
  public void BuiltIn_ReferrerAndReferenced_AreOnEveryCodeItemBuildUnitAndPackage(ItemKind kind)
  {
    // Given
    IntegrationCatalog catalog = IntegrationCatalog.BuiltIn;

    // When
    SourceIntegrationPoint referrer = catalog.SourcePoint(IntegrationCatalog.ReferrerId);
    TargetIntegrationPoint referenced = catalog.TargetPoint(IntegrationCatalog.ReferencedId);

    // Then
    Assert.True(referrer.IsAllowedOn(kind));
    Assert.True(referenced.IsAllowedOn(kind));
  }

  [Fact]
  public void SourcePointsOn_Namespace_IsEmpty()
  {
    // Given
    IntegrationCatalog catalog = IntegrationCatalog.BuiltIn;

    // When
    IReadOnlyList<SourceIntegrationPoint> points = catalog.SourcePointsOn(ItemKind.Namespace);

    // Then
    Assert.Empty(points);
  }

  [Theory]
  [InlineData(ItemKind.Type, ItemKind.Type, "references")]
  [InlineData(ItemKind.Namespace, ItemKind.CodeFile, "references")]
  [InlineData(ItemKind.Namespace, ItemKind.BuildUnit, "references")]
  [InlineData(ItemKind.BuildUnit, ItemKind.Namespace, "references")]
  [InlineData(ItemKind.Member, ItemKind.ExternalPackage, "references")]
  [InlineData(ItemKind.BuildUnit, ItemKind.BuildUnit, "package-reference")]
  public void RollUpFor_Calls_PicksTheFirstPatternThatJoinsTheBoxes(ItemKind from, ItemKind to, string expectedId)
  {
    // Given
    IntegrationCatalog catalog = IntegrationCatalog.BuiltIn;

    // When
    IntegrationPattern? pattern = catalog.RollUpFor(IntegrationCatalog.CallsId, from, to);

    // Then
    Assert.Equal(ItemId.Parse(expectedId), pattern?.Id);
  }

  [Fact]
  public void RollUpFor_BuildUnitToExternalPackage_IsPackageReference_ThroughPackageManagerToPackage()
  {
    // Given
    IntegrationCatalog catalog = IntegrationCatalog.BuiltIn;

    // When
    IntegrationPattern? pattern = catalog.RollUpFor(IntegrationCatalog.CallsId, ItemKind.BuildUnit, ItemKind.ExternalPackage);

    // Then
    Assert.Equal(IntegrationCatalog.PackageReferenceId, pattern?.Id);
  }

  [Fact]
  public void RollUpFor_CallsFromATypeIntoAPackageGroup_GivesReferences()
  {
    // Given
    IntegrationCatalog catalog = IntegrationCatalog.BuiltIn;

    // When
    IntegrationPattern? pattern = catalog.RollUpFor(IntegrationCatalog.CallsId, ItemKind.Type, ItemKind.PackageGroup);

    // Then
    Assert.Equal(IntegrationCatalog.ReferencesId, pattern?.Id);
  }

  [Fact]
  public void RollUpFor_CallsFromABuildUnitIntoAPackageGroup_GivesPackageReference()
  {
    // Given
    IntegrationCatalog catalog = IntegrationCatalog.BuiltIn;

    // When
    IntegrationPattern? pattern = catalog.RollUpFor(IntegrationCatalog.CallsId, ItemKind.BuildUnit, ItemKind.PackageGroup);

    // Then
    Assert.Equal(IntegrationCatalog.PackageReferenceId, pattern?.Id);
  }

  [Fact]
  public void BuiltIn_PackageTargetPoint_IsOnBuildUnitsAndExternalPackages_AndSourceCodeOnlyOnBuildUnits()
  {
    // Given
    IntegrationCatalog catalog = IntegrationCatalog.BuiltIn;

    // When
    TargetIntegrationPoint package = catalog.TargetPoint(IntegrationCatalog.PackageId);
    TargetIntegrationPoint sourceCode = catalog.TargetPoint(IntegrationCatalog.SourceCodeId);

    // Then
    Assert.True(package.IsAllowedOn(ItemKind.BuildUnit));
    Assert.True(package.IsAllowedOn(ItemKind.ExternalPackage));
    Assert.True(sourceCode.IsAllowedOn(ItemKind.BuildUnit));
    Assert.False(sourceCode.IsAllowedOn(ItemKind.ExternalPackage));
  }

  [Fact]
  public void RollUpFor_PatternThatRollsUpIntoNothing_IsNoPattern()
  {
    // Given
    IntegrationCatalog catalog = IntegrationCatalog.BuiltIn;

    // When
    IntegrationPattern? pattern = catalog.RollUpFor(IntegrationCatalog.CallsOutToId, ItemKind.System, ItemKind.System);

    // Then
    Assert.Null(pattern);
  }

  [Fact]
  public void CanJoin_References_TwoBuildUnits_IsFalse()
  {
    // Given
    IntegrationCatalog catalog = IntegrationCatalog.BuiltIn;
    IntegrationPattern references = catalog.Pattern(IntegrationCatalog.ReferencesId);

    // When
    bool canJoin = catalog.CanJoin(references, ItemKind.BuildUnit, ItemKind.BuildUnit);

    // Then
    Assert.False(canJoin);
  }

  [Fact]
  public void CanJoin_References_TypeAndBuildUnit_IsTrue()
  {
    // Given
    IntegrationCatalog catalog = IntegrationCatalog.BuiltIn;
    IntegrationPattern references = catalog.Pattern(IntegrationCatalog.ReferencesId);

    // When
    bool canJoin = catalog.CanJoin(references, ItemKind.Type, ItemKind.BuildUnit);

    // Then
    Assert.True(canJoin);
  }

  [Fact]
  public void StepBelow_CallsUnderPackageReference_IsReferences()
  {
    // Given
    IntegrationCatalog catalog = IntegrationCatalog.BuiltIn;

    // When
    ItemId step = catalog.StepBelow(IntegrationCatalog.CallsId, IntegrationCatalog.PackageReferenceId);

    // Then
    Assert.Equal(IntegrationCatalog.ReferencesId, step);
  }

  [Fact]
  public void StepBelow_CallsUnderReferences_IsCalls()
  {
    // Given
    IntegrationCatalog catalog = IntegrationCatalog.BuiltIn;

    // When
    ItemId step = catalog.StepBelow(IntegrationCatalog.CallsId, IntegrationCatalog.ReferencesId);

    // Then
    Assert.Equal(IntegrationCatalog.CallsId, step);
  }

  [Fact]
  public void BuiltIn_ReferencesCodeIn_PairsReferrerToReferenced_IsRollUpOnly_DoesNotBlockLoops()
  {
    // Given
    IntegrationCatalog catalog = IntegrationCatalog.BuiltIn;

    // When
    IntegrationPattern pattern = catalog.Pattern(IntegrationCatalog.ReferencesCodeInId);

    // Then
    Assert.Equal("references code in", pattern.Name);
    Assert.Equal(PatternOrigin.RollUpOnly, pattern.Origin);
    Assert.False(pattern.DoesBlockLoops);
    IntegrationPair pair = Assert.Single(pattern.Pairs);
    Assert.Equal(IntegrationCatalog.ReferrerId, pair.SourcePointId);
    Assert.Equal(IntegrationCatalog.ReferencedId, pair.TargetPointId);
    Assert.True(catalog.SourcePoint(IntegrationCatalog.ReferrerId).IsAllowedOn(ItemKind.Component));
    Assert.True(catalog.TargetPoint(IntegrationCatalog.ReferencedId).IsAllowedOn(ItemKind.Component));
  }

  [Theory]
  [InlineData(ItemKind.Component, ItemKind.Component, "references-code-in")]
  [InlineData(ItemKind.BuildUnit, ItemKind.Component, "references-code-in")]
  [InlineData(ItemKind.Namespace, ItemKind.Component, "references")]
  [InlineData(ItemKind.BuildUnit, ItemKind.BuildUnit, "package-reference")]
  public void RollUpFor_Calls_ReachesReferencesCodeIn_OnlyWhenAComponentIsAnEnd(ItemKind from, ItemKind to, string expectedId)
  {
    // Given
    IntegrationCatalog catalog = IntegrationCatalog.BuiltIn;

    // When
    IntegrationPattern? pattern = catalog.RollUpFor(IntegrationCatalog.CallsId, from, to);

    // Then
    Assert.Equal(ItemId.Parse(expectedId), pattern?.Id);
  }

  // A pattern with no pairs that rolls up into another, for checking a catalog's roll-up rules.
  private static IntegrationPattern PatternRollingUpInto(string id, string rollsUpIntoId)
  {
    ItemId patternId = ItemId.Parse(id);
    ItemId rollsUpInto = ItemId.Parse(rollsUpIntoId);

    return new IntegrationPattern(
      patternId,
      id,
      Array.Empty<IntegrationPair>(),
      false,
      ArrowHeadStyle.Open,
      PatternOrigin.Explicit,
      false,
      rollsUpInto);
  }

  private static IntegrationCatalog CatalogOf(params IntegrationPattern[] patterns)
  {
    return new IntegrationCatalog(Array.Empty<SourceIntegrationPoint>(), Array.Empty<TargetIntegrationPoint>(), patterns);
  }

  [Fact]
  public void BuiltIn_ExistingPatterns_AreExplicit_AndDoNotNeedACodeEnd()
  {
    // Given
    ItemId[] patternIds =
    {
      IntegrationCatalog.PackageReferenceId,
      IntegrationCatalog.CallsOutToId,
      IntegrationCatalog.CallsId,
      IntegrationCatalog.InheritsId,
      IntegrationCatalog.ImplementsId,
    };

    // When
    List<IntegrationPattern> patterns = patternIds.Select(IntegrationCatalog.BuiltIn.Pattern).ToList();

    // Then
    Assert.All(patterns, pattern => Assert.Equal(PatternOrigin.Explicit, pattern.Origin));
    Assert.All(patterns, pattern => Assert.False(pattern.DoesNeedCodeEnd));
  }

  [Fact]
  public void BuiltIn_SourcePointsOnBuildUnits_ArePackageManagerAndSourceReference()
  {
    // Given
    IntegrationCatalog catalog = IntegrationCatalog.BuiltIn;

    // When
    IReadOnlyList<SourceIntegrationPoint> points = catalog.SourcePointsOn(ItemKind.BuildUnit);

    // Then
    Assert.Collection(
      points,
      point =>
      {
        Assert.Equal(ItemId.Parse("package-manager"), point.Id);
        Assert.Equal("package manager", point.Name);
        Assert.Equal(IntegrationIcon.Package, point.Icon);
        Assert.True(point.IsAutomatic);
        Assert.True(point.DoesBlockLoops);
      },
      point =>
      {
        Assert.Equal(ItemId.Parse("source-reference"), point.Id);
        Assert.Equal("source reference", point.Name);
        Assert.Equal(IntegrationIcon.Package, point.Icon);
        Assert.True(point.IsAutomatic);
        Assert.True(point.DoesBlockLoops);
      });
  }

  [Fact]
  public void BuiltIn_InheritsAndImplements_HaveHollowArrowHeads_AndTheRestOpen()
  {
    // Given
    IntegrationCatalog catalog = IntegrationCatalog.BuiltIn;

    // When
    ArrowHeadStyle inherits = catalog.Pattern(IntegrationCatalog.InheritsId).ArrowHead;
    ArrowHeadStyle implements = catalog.Pattern(IntegrationCatalog.ImplementsId).ArrowHead;
    ArrowHeadStyle calls = catalog.Pattern(IntegrationCatalog.CallsId).ArrowHead;
    ArrowHeadStyle packageReference = catalog.Pattern(IntegrationCatalog.PackageReferenceId).ArrowHead;

    // Then
    Assert.Equal(ArrowHeadStyle.Hollow, inherits);
    Assert.Equal(ArrowHeadStyle.Hollow, implements);
    Assert.Equal(ArrowHeadStyle.Open, calls);
    Assert.Equal(ArrowHeadStyle.Open, packageReference);
  }

  [Fact]
  public void BuiltIn_PackageReference_PairsPackageManagerToPackageAndSourceReferenceToSourceCode()
  {
    // Given
    IntegrationCatalog catalog = IntegrationCatalog.BuiltIn;
    ItemId patternId = ItemId.Parse("package-reference");

    // When
    IntegrationPattern pattern = catalog.Pattern(patternId);

    // Then
    Assert.Equal("package reference", pattern.Name);
    Assert.True(pattern.DoesBlockLoops);
    Assert.Collection(
      pattern.Pairs,
      pair =>
      {
        Assert.Equal(ItemId.Parse("package-manager"), pair.SourcePointId);
        Assert.Equal(ItemId.Parse("package"), pair.TargetPointId);
      },
      pair =>
      {
        Assert.Equal(ItemId.Parse("source-reference"), pair.SourcePointId);
        Assert.Equal(ItemId.Parse("source-code"), pair.TargetPointId);
      });

    TargetIntegrationPoint package = catalog.TargetPoint(ItemId.Parse("package"));
    Assert.Equal("package", package.Name);
    Assert.Equal(IntegrationIcon.Package, package.Icon);
    Assert.True(package.IsAutomatic);
    Assert.True(package.IsAllowedOn(ItemKind.BuildUnit));

    TargetIntegrationPoint sourceCode = catalog.TargetPoint(ItemId.Parse("source-code"));
    Assert.Equal("source code", sourceCode.Name);
    Assert.True(sourceCode.IsAutomatic);
    Assert.True(sourceCode.IsAllowedOn(ItemKind.BuildUnit));
  }

  [Fact]
  public void SourcePointsOn_Component_IsEmpty()
  {
    // Given
    IntegrationCatalog catalog = IntegrationCatalog.BuiltIn;

    // When
    IReadOnlyList<SourceIntegrationPoint> points = catalog.SourcePointsOn(ItemKind.Component);

    // Then
    Assert.Empty(points);
  }

  [Fact]
  public void PairsFrom_PackageManager_IsThePackageReferencePairToPackage()
  {
    // Given
    IntegrationCatalog catalog = IntegrationCatalog.BuiltIn;

    // When
    IReadOnlyList<PatternPair> pairs = catalog.PairsFrom(ItemId.Parse("package-manager"));

    // Then
    PatternPair only = Assert.Single(pairs);
    Assert.Equal(ItemId.Parse("package-reference"), only.Pattern.Id);
    Assert.Equal(ItemId.Parse("package"), only.Pair.TargetPointId);
  }

  [Fact]
  public void SourcePoint_UnknownId_Throws()
  {
    // Given
    IntegrationCatalog catalog = IntegrationCatalog.BuiltIn;

    // When / Then
    Assert.Throws<DomainRuleException>(() => catalog.SourcePoint(ItemId.Parse("no-such-point")));
  }

  [Theory]
  [InlineData(ItemKind.System)]
  [InlineData(ItemKind.ExternalSystem)]
  public void SourcePointsOn_SystemAndExternalSystem_IsSystemDependencyWithAnArrow(ItemKind kind)
  {
    // Given
    IntegrationCatalog catalog = IntegrationCatalog.BuiltIn;

    // When
    IReadOnlyList<SourceIntegrationPoint> points = catalog.SourcePointsOn(kind);

    // Then
    SourceIntegrationPoint point = Assert.Single(points);
    Assert.Equal(ItemId.Parse("system-dependency"), point.Id);
    Assert.Equal("system dependency", point.Name);
    Assert.Equal(IntegrationIcon.Arrow, point.Icon);
    Assert.True(point.IsAutomatic);
    Assert.False(point.DoesBlockLoops);
  }

  [Fact]
  public void PairsFrom_SystemDependency_IsCallsOutToSystemDependencyTarget()
  {
    // Given
    IntegrationCatalog catalog = IntegrationCatalog.BuiltIn;

    // When
    IReadOnlyList<PatternPair> pairs = catalog.PairsFrom(ItemId.Parse("system-dependency"));

    // Then
    PatternPair pair = Assert.Single(pairs);
    Assert.Equal(ItemId.Parse("calls-out-to"), pair.Pattern.Id);
    Assert.Equal("calls out to", pair.Pattern.Name);
    TargetIntegrationPoint target = catalog.TargetPoint(pair.Pair.TargetPointId);
    Assert.Equal(ItemId.Parse("system-dependency-target"), target.Id);
    Assert.Equal("system dependency target", target.Name);
    Assert.Equal(IntegrationIcon.Arrow, target.Icon);
    Assert.True(target.IsAutomatic);
    Assert.True(target.IsAllowedOn(ItemKind.System));
    Assert.True(target.IsAllowedOn(ItemKind.ExternalSystem));
    Assert.False(target.IsAllowedOn(ItemKind.BuildUnit));
  }

  [Fact]
  public void CallsOutTo_DoesNotBlockLoops()
  {
    // Given
    IntegrationCatalog catalog = IntegrationCatalog.BuiltIn;

    // When
    IntegrationPattern pattern = catalog.Pattern(ItemId.Parse("calls-out-to"));

    // Then
    Assert.False(pattern.DoesBlockLoops);
  }

  [Fact]
  public void BuiltIn_Calls_PairsReferenceToTarget_OnTypesAndMembers_DoesNotBlockLoops()
  {
    // Given
    IntegrationCatalog catalog = IntegrationCatalog.BuiltIn;

    // When
    IntegrationPattern pattern = catalog.Pattern(ItemId.Parse("calls"));

    // Then
    Assert.Equal("calls", pattern.Name);
    Assert.False(pattern.DoesBlockLoops);
    Assert.True(pattern.HasPair(ItemId.Parse("reference"), ItemId.Parse("target")));
    Assert.Single(pattern.Pairs);

    SourceIntegrationPoint reference = catalog.SourcePoint(ItemId.Parse("reference"));
    Assert.Equal(IntegrationIcon.Call, reference.Icon);
    Assert.False(reference.DoesBlockLoops);
    Assert.True(reference.IsAllowedOn(ItemKind.Type));
    Assert.True(reference.IsAllowedOn(ItemKind.Member));

    TargetIntegrationPoint target = catalog.TargetPoint(ItemId.Parse("target"));
    Assert.Equal(IntegrationIcon.Call, target.Icon);
    Assert.True(target.IsAllowedOn(ItemKind.Type));
    Assert.True(target.IsAllowedOn(ItemKind.Member));
  }

  [Fact]
  public void BuiltIn_Inherits_PairsDerivedToBase_OnTypes_BlocksLoops()
  {
    // Given
    IntegrationCatalog catalog = IntegrationCatalog.BuiltIn;

    // When
    IntegrationPattern pattern = catalog.Pattern(ItemId.Parse("inherits"));

    // Then
    Assert.Equal("inherits", pattern.Name);
    Assert.True(pattern.DoesBlockLoops);
    Assert.True(pattern.HasPair(ItemId.Parse("derived"), ItemId.Parse("base")));
    Assert.Single(pattern.Pairs);

    SourceIntegrationPoint derived = catalog.SourcePoint(ItemId.Parse("derived"));
    Assert.Equal(IntegrationIcon.Inherits, derived.Icon);
    Assert.True(derived.DoesBlockLoops);
    Assert.True(derived.IsAllowedOn(ItemKind.Type));
    Assert.False(derived.IsAllowedOn(ItemKind.Member));

    TargetIntegrationPoint basePoint = catalog.TargetPoint(ItemId.Parse("base"));
    Assert.Equal(IntegrationIcon.Inherits, basePoint.Icon);
    Assert.True(basePoint.IsAllowedOn(ItemKind.Type));
    Assert.False(basePoint.IsAllowedOn(ItemKind.Member));
  }

  [Fact]
  public void BuiltIn_Implements_PairsTypeToInterface_OnTypes_BlocksLoops()
  {
    // Given
    IntegrationCatalog catalog = IntegrationCatalog.BuiltIn;

    // When
    IntegrationPattern pattern = catalog.Pattern(ItemId.Parse("implements"));

    // Then
    Assert.Equal("implements", pattern.Name);
    Assert.True(pattern.DoesBlockLoops);
    Assert.True(pattern.HasPair(ItemId.Parse("type"), ItemId.Parse("interface")));
    Assert.Single(pattern.Pairs);

    SourceIntegrationPoint type = catalog.SourcePoint(ItemId.Parse("type"));
    Assert.Equal(IntegrationIcon.Implements, type.Icon);
    Assert.True(type.DoesBlockLoops);
    Assert.True(type.IsAllowedOn(ItemKind.Type));
    Assert.False(type.IsAllowedOn(ItemKind.Member));

    TargetIntegrationPoint interfacePoint = catalog.TargetPoint(ItemId.Parse("interface"));
    Assert.Equal(IntegrationIcon.Implements, interfacePoint.Icon);
    Assert.True(interfacePoint.IsAllowedOn(ItemKind.Type));
  }

  [Fact]
  public void SourcePointsOn_Type_IsReferenceDerivedType()
  {
    // When
    IReadOnlyList<SourceIntegrationPoint> points = IntegrationCatalog.BuiltIn.SourcePointsOn(ItemKind.Type);

    // Then
    Assert.Collection(
      points,
      point => Assert.Equal(ItemId.Parse("reference"), point.Id),
      point => Assert.Equal(ItemId.Parse("derived"), point.Id),
      point => Assert.Equal(ItemId.Parse("type"), point.Id));
  }

  [Fact]
  public void SourcePointsOn_Member_IsReference()
  {
    // When
    IReadOnlyList<SourceIntegrationPoint> points = IntegrationCatalog.BuiltIn.SourcePointsOn(ItemKind.Member);

    // Then
    SourceIntegrationPoint point = Assert.Single(points);
    Assert.Equal(ItemId.Parse("reference"), point.Id);
  }

  [Fact]
  public void RegionPatterns_AreOnRegionsOnly()
  {
    // Given
    IntegrationCatalog catalog = IntegrationCatalog.BuiltIn;
    ItemKind[] otherKinds = Enum.GetValues<ItemKind>().Where(kind => kind != ItemKind.Region).ToArray();

    // When
    IReadOnlyList<SourceIntegrationPoint> points = catalog.SourcePointsOn(ItemKind.Region);
    IntegrationPattern dependsOn = catalog.Pattern(IntegrationCatalog.DependsOnId);
    IntegrationPattern resultsInCallsTo = catalog.Pattern(IntegrationCatalog.ResultsInCallsToId);

    // Then
    Assert.Equal(new[] { IntegrationCatalog.DependentRegionId, IntegrationCatalog.CallingRegionId }, points.Select(point => point.Id));
    Assert.Equal(new[] { IntegrationIcon.DependsOn, IntegrationIcon.ResultsInCalls }, points.Select(point => point.Icon));
    Assert.Equal("depends on", dependsOn.Name);
    Assert.True(dependsOn.DoesBlockLoops);
    Assert.True(dependsOn.HasPair(IntegrationCatalog.DependentRegionId, IntegrationCatalog.NeededRegionId));
    Assert.Equal("results in calls to", resultsInCallsTo.Name);
    Assert.False(resultsInCallsTo.DoesBlockLoops);
    Assert.True(resultsInCallsTo.HasPair(IntegrationCatalog.CallingRegionId, IntegrationCatalog.CalledRegionId));
    Assert.All(otherKinds, kind =>
    {
      Assert.False(catalog.CanJoin(dependsOn, kind, ItemKind.Region));
      Assert.False(catalog.CanJoin(dependsOn, ItemKind.Region, kind));
      Assert.False(catalog.CanJoin(resultsInCallsTo, kind, ItemKind.Region));
      Assert.False(catalog.CanJoin(resultsInCallsTo, ItemKind.Region, kind));
    });
  }
}
