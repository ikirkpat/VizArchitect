# API contract: VizArchitect.Core.Api and VizArchitect.CodePort changes

The app has no HTTP API. These are the C# contracts: the app ↔ Core (`VizArchitect.Core.Api`) and
Core ↔ language adapters (`VizArchitect.CodePort`). Unchanged members aren't listed.

## VizArchitect.Core.Api

```text
IOpenSystem [CHANGED]
  LanguageAdapters: IReadOnlyList<LanguageAdapterDto>                                    [NEW]
  IsGenerating: bool                                                                     [NEW]

  GenerateCode(buildUnits: IReadOnlyList<BuildUnitRef>) -> Task                          [NEW]
    Generates (or refreshes) these build units, then every build unit their code uses that
    has never been generated, adding missing ones. One Changed when done.
    throws DomainRuleException   (no such build unit; code is already being generated)
  RefreshAllCode() -> Task                                                               [NEW]
    Every build unit with a language adapter and a code path; sets LastRefreshedAt.
    throws DomainRuleException   (code is already being generated)
  CodeMapFor(request: CodeMapRequest) -> CodeMapDto                                       [NEW]
    throws DomainRuleException   (no such component, build unit, package or node)
  SetCodeGrouping(grouping: CodeGrouping) -> void                                        [NEW]

  AddBuildUnit(componentId, id, name, description, codePath,
               languageAdapterId: ItemId?) -> void                                       [CHANGED]
    throws DomainRuleException   (+ no such language adapter)
  EditBuildUnit(componentId, currentId, id, name, description, codePath,
                languageAdapterId: ItemId?) -> void                                      [CHANGED]
    throws DomainRuleException   (+ no such language adapter)
  AddIntegration(link: IntegrationRef) -> void                                           [CHANGED]
    throws DomainRuleException   (+ an end is code: "Links between code come only from the code.")
  RemoveIntegration(link: IntegrationRef) -> void                                        [CHANGED]
    throws DomainRuleException   (+ the link was found in code)
  SourcePointsOn(kind)   unchanged signature; Type → reference, derived, type;
                                              Member → reference
  Current: SystemDto                                                                     [CHANGED]

BuildUnitRef [NEW] readonly record struct
  ComponentId: ItemId
  Id: ItemId

LanguageAdapterDto [NEW] readonly record struct
  Id: ItemId
  Name: string

SystemDto [CHANGED]
  + CodeGrouping: CodeGrouping
  + ExternalPackages: IReadOnlyList<ExternalPackageDto>
  (other fields unchanged)

BuildUnitDto [CHANGED]
  + LanguageAdapterId: ItemId?
  + HasCode: bool                       generated at least once
  + LastGeneratedAt: DateTimeOffset?
  + CodeProblem: string?                "code not found" reason
  + IsMarkedNew: bool                   added or generated along the way this session
  (Id, Name, Description, CodePath, ComponentId unchanged)

ExternalPackageDto [NEW] sealed record
  Key: string                           name@version
  Name: string
  Version: string
  IsPlatform: bool

IntegrationDto [CHANGED]
  + IsFromCode: bool

LinkEndRef [CHANGED]
  + CodeOwner: CodeOwnerRef?
  + CodeKey: CodeKey?
  + static ForCode(kind: ItemKind, owner: CodeOwnerRef, key: CodeKey)

CodeOwnerRef [NEW] readonly record struct
  BuildUnit: BuildUnitRef?
  PackageKey: string?
  static ForBuildUnit(componentId, id), static ForPackage(key)

CodeMapRequest [NEW] sealed record
  Scope: CodeScopeRef
  Expanded: IReadOnlyCollection<CodeBoxRef>
  ShowsPlatformLibraries: bool

CodeScopeRef [NEW] readonly record struct
  ComponentId: ItemId?                  component level
  Box: CodeBoxRef?                      build unit, package or node level
  static ForComponent(id), static ForBox(box)

CodeBoxRef [NEW] readonly record struct
  Owner: CodeOwnerRef
  Key: CodeKey?                         null = the build unit or package itself

CodeMapDto [NEW] sealed record
  Boxes: IReadOnlyList<CodeBoxDto>      top-level boxes; expanded ones hold Children
  Lines: IReadOnlyList<CodeLineDto>
  Path: IReadOnlyList<CodeCrumbDto>     build unit › … › scope, in the system's grouping

CodeBoxDto [NEW] sealed record
  Ref: CodeBoxRef
  Name: string
  KindLabel: string                     «build unit», «namespace», «class», «method», …
  Kind: CodeNodeKind?                   null for a build unit or package
  Ownership: CodeOwnership              Viewed | OtherOwned | External
  CanExpand: bool                       has contents (not a member)
  IsExpanded: bool
  IsAtEdge: bool                        stands for a far end off this level
  Children: IReadOnlyList<CodeBoxDto>
  LastGeneratedAt: DateTimeOffset?      build unit boxes
  CodeProblem: string?                  build unit boxes
  IsMarkedNew: bool                     build unit boxes

CodeLineDto [NEW] sealed record
  From: CodeBoxRef
  To: CodeBoxRef                        same as From for a self call
  PatternName: string
  Count: int                            links rolled into this line
  Mismatch: MismatchDto?

MismatchDto [NEW] sealed record
  BuildUnit: BuildUnitRef
  BuildUnitName: string
  LastGeneratedAt: DateTimeOffset?      null = never generated
  CanRefresh: bool                      false when the build unit is gone

CodeCrumbDto [NEW] sealed record
  Name: string
  Scope: CodeScopeRef
```

## VizArchitect.Domain.Common

```text
CodeKey [NEW] sealed record          Parse(text) → non-empty, trimmed; Value: string
CodeGrouping [NEW] enum              Namespace (default), Folder
CodeNodeKind [NEW] enum              Namespace, Folder, File, Type, Member
CodeOwnership [NEW] enum             Viewed, OtherOwned, External
ItemKind [CHANGED]                   + Type, + Member
IntegrationIcon [CHANGED]            + Call, + Inherits, + Implements
```

## VizArchitect.CodePort [NEW]

```text
ICodeAdapter [NEW] interface
  Id: ItemId                            e.g. csharp
  Name: string                          e.g. C#
  Read(projectFilePath: string) -> Task<CodeReadResult>
    never throws for unreadable code; returns Problem instead

CodeReadResult [NEW] sealed record
  Nodes: IReadOnlyList<CodeNodeInfo>                public only
  Links: IReadOnlyList<CodeLinkInfo>                credited to public callers
  ProjectReferences: IReadOnlyList<string>          full paths of referenced project files
  Packages: IReadOnlyList<CodePackageInfo>          touched nodes only
  Problem: string?                                  set → nothing else is filled

CodeNodeInfo [NEW] sealed record
  Key: CodeKey
  Kind: CodeNodeKind
  KindLabel: string
  Name: string
  NamespaceParent: CodeKey?
  FolderParent: CodeKey?

CodeLinkInfo [NEW] sealed record
  Kind: CodeLinkKind                    Calls | Inherits | Implements
  SourceKey: CodeKey
  Target: CodeTargetInfo

CodeTargetInfo [NEW] sealed record
  Key: CodeKey
  ProjectPath: string?                  set → in another project
  PackageKey: string?                   set → in a package
                                        neither → in this project

CodePackageInfo [NEW] sealed record
  Key: string                           name@version
  Name: string
  Version: string
  IsPlatform: bool
  Nodes: IReadOnlyList<CodeNodeInfo>

CodeLinkKind [NEW] enum                 Calls, Inherits, Implements
```

## VizArchitect.CodePort.Net [NEW]

```text
ServiceCollectionExtensions.AddCSharpCodeAdapter(services) -> IServiceCollection
  registers CSharpCodeAdapter as ICodeAdapter (single instance)
```
