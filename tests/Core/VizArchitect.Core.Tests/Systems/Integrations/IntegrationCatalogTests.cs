using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems.Integrations;

public class IntegrationCatalogTests
{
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
}
