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
}
