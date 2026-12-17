using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;
using static VizArchitect.App.Desktop.Tests.ViewModels.ChangeTrees;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class PlanChangePathTests
{
  [Fact]
  public void Of_UsesHashSlashAndDot()
  {
    // Given
    PlanChangeDto api = BuildUnit(CoreComponentId, "api", "API");
    PlanChangeDto miRead = Namespace(ApiOwner, "MiRead", "MiRead");
    PlanChangeDto apiNamespace = Namespace(ApiOwner, "MiRead.Api", "Api");
    PlanChangeDto endpoints = Namespace(ApiOwner, "Endpoints", "Endpoints");
    PlanChangeDto classrooms = Namespace(ApiOwner, "Endpoints.Classrooms", "Classrooms");
    PlanChangeDto json = Package("json@13.0.1", "Newtonsoft.Json");
    PlanChangeDto newtonsoft = Code(ItemKind.Namespace, CodeOwnerRef.ForPackage("json@13.0.1"), "N:Newtonsoft", "Newtonsoft", "«namespace»", false);
    PlanChangeDto logging = Entry(PlanItemRef.ForPackageGroup(ItemId.Parse("logging")), "Logging", "«package group»", false);
    PlanChangeDto outer = Code(ItemKind.Type, ApiOwner, "T:Outer", "Outer", "«class»", false);
    PlanChangeDto get = Code(ItemKind.Member, ApiOwner, "M:Outer.Get", "Get", "«method»", false);

    // When
    string? unitPath = PlanChangePath.Of(new[] { api, miRead, apiNamespace });
    string? namespacePath = PlanChangePath.Of(new[] { endpoints, classrooms });
    string? packagePath = PlanChangePath.Of(new[] { json, newtonsoft });
    string? groupPath = PlanChangePath.Of(new[] { logging, json });
    string? memberPath = PlanChangePath.Of(new[] { outer, get });
    string? noPath = PlanChangePath.Of(Array.Empty<PlanChangeDto>());

    // Then
    Assert.Equal("API#MiRead/Api/", unitPath);
    Assert.Equal("Endpoints/Classrooms/", namespacePath);
    Assert.Equal("Newtonsoft.Json#Newtonsoft/", packagePath);
    Assert.Equal("Logging/Newtonsoft.Json#", groupPath);
    Assert.Equal("Outer.Get", memberPath);
    Assert.Null(noPath);
  }

  /// <summary>An external package's entry, Modified only for what it holds.</summary>
  internal static PlanChangeDto Package(string key, string name, params PlanChangeDto[] children)
  {
    CodeBoxRef box = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage(key));
    return Entry(PlanItemRef.ForBox(ItemKind.ExternalPackage, box), name, "«external package»", false, children);
  }
}
