# Class diagram: VizArchitect.Core (with CodePort and CodePort.Net)

```mermaid
classDiagram
  direction LR

  class CodeNodeInfo {
    <<CodePort record CHANGED>>
    +Key, Kind, KindLabel, Name
    +Spot?
    +Details? NEW
  }
  class SymbolReader {
    <<CodePort.Net CHANGED>>
    +MemberNode(member, typeKey, spot) adds details
  }
  class MemberDetails {
    <<CodePort.Net NEW>>
    +Of(member) parameters, returnType
  }
  class NodeNames {
    <<CodePort.Net>>
    type display format
  }
  class CSharpPlanningHelp {
    <<CodePort.Net unchanged>>
    +ParametersField, ReturnTypeField
    +NameFor(...)
    +KeyFor(...)
  }
  class ReadMapping {
    <<CHANGED>>
    -BuildUnitNodeOf(): keeps Details
  }
  class CodeNode {
    +Name, KindLabel, Key
    +Description?
    +Details
  }
  class CodeFiles {
    <<CHANGED>>
    -ToDocument / FromDocument: details
  }
  class CodeNodeFileDocument {
    <<record CHANGED>>
    +Details? NEW, left out when empty
  }
  class CodeMapBuilder {
    <<CHANGED>>
    -node boxes: Description, Details from CodeNode
  }
  class CodeMapBox {
    <<record CHANGED>>
    +Description? NEW
    +Details? NEW
  }
  class CodeMapMapper {
    <<ApiAdapters CHANGED>>
    +ToDto(box): Description, Details
  }
  class CodeBoxDto {
    <<Core.Api unchanged>>
    +Description?
    +Details?
  }
  class OpenSystemApi {
    <<ApiAdapters CHANGED>>
    +EditCodeNode(node, label, name, description, details)
    -ChangesItsKey(current, label, name, details) CHANGED: given name
  }
  class PlanEditor {
    <<unchanged>>
    +Fold(): keeps fields differing from actual
  }
  class CodeNodeEntry {
    <<unchanged>>
    actual fields include node.Details
  }

  SymbolReader --> MemberDetails
  MemberDetails --> NodeNames
  MemberDetails ..> CSharpPlanningHelp : field names
  SymbolReader --> CodeNodeInfo
  ReadMapping --> CodeNodeInfo
  ReadMapping --> CodeNode
  CodeFiles --> CodeNodeFileDocument
  CodeFiles --> CodeNode
  CodeMapBuilder --> CodeNode
  CodeMapBuilder --> CodeMapBox
  CodeMapMapper --> CodeMapBox
  CodeMapMapper --> CodeBoxDto
  OpenSystemApi --> CSharpPlanningHelp : via PlanningHelpFinder
  OpenSystemApi --> PlanEditor : via SetPlanEntryChange
  PlanEditor --> CodeNodeEntry
```

Domain concepts: Member = a `CodeNode` of kind member, its parameters and return type = its
`Details`; Type = the member's parent `CodeNode`; Plan Change = the member's entry folded by
`PlanEditor`; Actual State = the system the entry's fields are compared with (`CodeNodeEntry`);
Method Flow, Member Use, Link = unchanged (marked by 027's `ChangeFollowers` only on a signature
change).
