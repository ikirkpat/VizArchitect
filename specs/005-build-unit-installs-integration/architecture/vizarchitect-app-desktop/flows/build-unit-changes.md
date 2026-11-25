# Flow: Links when build units change (request breakdown 11)

```mermaid
flowchart TB
  U((Architect)) -->|Remove build unit| RB
  U -->|Edit / Rename with new ID| EB
  U -->|Remove component / new component ID| RC

  subgraph VM["ComponentLevelViewModel"]
    RB[RemoveBuildUnit: count Current.Integrations<br/>touching it, grouped by PatternName]
    Q{any?}
    Q1[DialogText.RemoveBuildUnitQuestionFormat]
    Q2[DialogText.RemoveBuildUnitWithLinksQuestionFormat<br/>+ LinkCountLineFormat per pattern]
    CF[dialogs.Confirm]
  end

  subgraph Core
    RBC[RemoveBuildUnitChange.ApplyTo:<br/>FilesToWrite += SourcesLinkingTo it<br/>SoftwareSystem.RemoveBuildUnit drops its links]
    EBC[EditBuildUnitChange.ApplyTo:<br/>ID change → re-point links,<br/>FilesToWrite += SourcesLinkingTo it]
    RCC[RemoveComponentChange / EditComponentChange:<br/>drop or re-point links, write outside sources]
  end

  RB --> Q
  Q -->|no| Q1 --> CF
  Q -->|yes| Q2 --> CF
  CF -->|Remove| RBC
  EB --> EBC
  RC --> RCC
```

The question reads: `Remove "{name}"? Its integrations will be removed too.`, then one line per
pattern, such as `package reference: 3`.
