# Flow: Save and open links (request breakdown 10, 12)

```mermaid
flowchart TB
  subgraph Save
    P[OpenSystem.Save: merged FilesToWrite] --> W[JsonSystemFolderStore.Save]
    W --> SB[SerializeBuildUnit: + outgoing links<br/>from SoftwareSystem.Integrations where Source = it]
    SB --> F[(build-units/c.id.json<br/>integrations: sourcePoint, targetComponentId,<br/>targetBuildUnitId, targetPoint, pattern)]
    W --> SJ[(system.json formatVersion 3)]
  end

  subgraph Open
    F2[(build-units/*.json)] --> LB[LoadBuildUnit: parse link IDs<br/>bad ID → SystemFolderException naming file]
    LB --> RS[SoftwareSystem.Restore: build units, then links<br/>through AddIntegration's rules]
    RS -->|rule broken / unknown point or pattern| X[SystemFolderException:<br/>The system in this folder can't be opened: …]
    V1[(format 1 or 2: no integrations field)] --> LB
  end
```

Breakdown 12 (links found from the code later) has nothing to build now. Links keep their IDs and
pattern in the file, so a later refresh can match them.
