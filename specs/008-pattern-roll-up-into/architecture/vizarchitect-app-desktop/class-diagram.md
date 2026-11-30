# Class diagram: VizArchitect.App.Desktop (with Core, Core.Api and Domain.Common)

```mermaid
classDiagram
  direction LR

  namespace DomainCommon {
    class ItemKind {
      <<enum, CHANGED>>
      Component; BuildUnit; System; ExternalSystem; Type; Member
      + Namespace; CodeFolder; CodeFile; ExternalPackage
    }
    class PatternOrigin {
      <<enum, NEW>>
      Explicit; RollUpOnly
    }
  }

  namespace CoreIntegrations {
    class IntegrationPattern {
      <<CHANGED>>
      Id; Name; Pairs; DoesBlockLoops; ArrowHead
      + Origin: PatternOrigin
      + NeedsCodeEnd: bool
      + RollsUpInto: ItemId?
    }
    class IntegrationCatalog {
      <<CHANGED>>
      + ReferencesId, ReferrerId, ReferencedId
      + CanJoin(pattern, fromKind, toKind) bool
      + RollUpFor(patternId, fromKind, toKind) IntegrationPattern?
      + StepBelow(foundPatternId, linePatternId) ItemId
      SourcePointsOn(kind) ~ Explicit patterns' points only
      MakeBuiltIn() ~ + AddReferences, roll-ups, chain check
    }
  }

  namespace CoreSystems {
    class SoftwareSystem {
      <<CHANGED>>
      RequireLinkIsAllowed() ~ refuses RollUpOnly
      RequireCodeLinkFits() ~ refuses RollUpOnly
      ItemKindOf(CodeNodeKind) ~ new kinds
      Integrations
    }
  }

  namespace CoreCodeMaps {
    class CodeMapBuilder {
      <<CHANGED>>
      PatternOfLineFor() ~ catalog.RollUpFor
      KindOf(box) ItemKind [NEW]
      AddSavedLinks(component) [NEW]
    }
    class LineTally {
      <<CHANGED>>
      Add(from, to, linePattern, isRollUp, step, found, mismatch)
      AddSaved(from, to, link) [NEW]
      All() ~ merges roll-ups into saved lines
    }
    class CodeMapLine {
      <<CHANGED>>
      From; To; PatternId?; Count; Mismatch; Breakdown
      + IsRollUp: bool
      + SavedLink: Integration?
      + IsMissingReference: bool
    }
    class CodePatternCount {
      <<CHANGED>>
      PatternId; Count
      + Parts: list of CodePatternCount
    }
  }

  namespace CoreApi {
    class CodeLineDto {
      <<CHANGED>>
      PatternName? ~ null only for the plain line
      + IsRollUp; Link: IntegrationRef?; IsMissingReference
    }
    class PatternCountDto {
      <<CHANGED>>
      PatternName; Count
      + Parts
    }
    class CodeMapMapper {
      <<CHANGED>>
      ToDto(CodeMapLine)
    }
  }

  namespace App {
    class ComponentLevelViewModel {
      <<CHANGED>>
      Reload() ~ lines from CodeMapFor only
      LineMenuItems ~ Remove if Link; Breakdown if IsRollUp
      LinesInThisComponent() [REMOVED]
    }
    class MapLevelViewModel {
      <<CHANGED>>
      LineFor(CodeLineDto) ~ Link, IsRollUp, IsMissingReference
      ShowBreakdown() ~ saved link + nested parts
      MismatchText ~ + missing-reference text
    }
    class MapLineViewModel {
      <<CHANGED>>
      Link; Label; Count; Mismatch; IsRollUp; Breakdown
      + IsMissingReference
    }
    class MapCanvas {
      <<CHANGED>>
      label shown when Label not empty
      warning marker for Mismatch or IsMissingReference
    }
  }

  IntegrationPattern --> PatternOrigin
  IntegrationCatalog --> "*" IntegrationPattern
  IntegrationCatalog ..> ItemKind
  SoftwareSystem ..> IntegrationCatalog
  CodeMapBuilder ..> IntegrationCatalog : RollUpFor
  CodeMapBuilder --> LineTally
  CodeMapBuilder ..> SoftwareSystem : Integrations
  LineTally ..> CodeMapLine
  CodeMapLine --> CodePatternCount
  CodeMapMapper ..> CodeMapLine
  CodeMapMapper ..> CodeLineDto
  CodeLineDto --> PatternCountDto
  ComponentLevelViewModel --|> MapLevelViewModel
  MapLevelViewModel ..> CodeLineDto
  MapLevelViewModel --> MapLineViewModel
  MapCanvas ..> MapLineViewModel
```

`CodeLevelViewModel` (a build unit's own map) needs no change of its own: it uses
`MapLevelViewModel.LineFor`, so its rolled-up lines become labeled "references" lines.
