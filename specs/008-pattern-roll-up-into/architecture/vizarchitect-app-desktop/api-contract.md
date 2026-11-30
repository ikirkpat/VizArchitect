# API contract: VizArchitect.Core.Api changes

The app has no HTTP API. This is the C# contract between the app and Core. Unchanged members
aren't listed.

```text
IOpenSystem
  CodeMapFor(request: CodeMapRequest) -> CodeMapDto                                [CHANGED]
    Component scope: Lines also hold the saved links that start at the component's build
    units, merged with rolled-up "package reference" lines. Build-unit-level and node scopes:
    rolled-up lines carry their pattern ("references") instead of none.
    throws DomainRuleException   unchanged
  AddIntegration(link: IntegrationRef) -> void                                     [CHANGED]
    throws DomainRuleException   (+ the pattern is roll-up only)
  SourcePointsOn(kind: ItemKind) -> IReadOnlyList<SourcePointDto>                  [CHANGED]
    Only points an Explicit pattern uses; never "referrer".
  IntegrationPatterns: IReadOnlyList<IntegrationPatternDto>                        [CHANGED]
    + "references" (so View → Line Labels lists it)
  RemoveIntegration(link: IntegrationRef) -> void                                  unchanged
  Changed: event                                                                    unchanged

CodeLineDto [CHANGED] record
  From: CodeBoxRef; To: CodeBoxRef; Count: int; Mismatch: MismatchDto?;
  ArrowHead: ArrowHeadStyle                                                         unchanged
  PatternName: string?          null only for the plain line                        [CHANGED]
  Breakdown: IReadOnlyList<PatternCountDto>                                         [CHANGED]
    each entry may hold Parts
  IsRollUp: bool                has rolled-up links; Show Breakdown applies          [NEW]
  Link: IntegrationRef?         the saved link the line shows, if any                [NEW]
  IsMissingReference: bool      rolled-up "package reference" between two build
                                units with no saved link                            [NEW]

PatternCountDto [CHANGED] record
  PatternName: string; Count: int                                                   unchanged
  Parts: IReadOnlyList<PatternCountDto>   empty when the pattern is the found one   [NEW]

ItemKind [CHANGED] enum (Domain.Common)
  + Namespace, CodeFolder, CodeFile, ExternalPackage

PatternOrigin [NEW] enum (Domain.Common)
  Explicit, RollUpOnly
```

`IntegrationPatternDto` doesn't gain `Origin`, `NeedsCodeEnd` or `RollsUpInto`: the app doesn't
use them.
