# Flow: See and remove "calls out to" links (request breakdown 7, 7.1)

```mermaid
flowchart TB
  U((Architect))

  subgraph View["Map"]
    DR[MapCanvas: arrow from caller to called, label "calls out to"]
    SEL[click a line → SelectedLine]
  end

  subgraph VM["App view models"]
    WL[WorldLevelViewModel.Reload:<br/>MapLineViewModel per link whose source is a system;<br/>keys = system IDs]
    RI[MapLevelViewModel.RemoveIntegrationCommand<br/>line menu, Delete or Backspace; no question]
    ER[dialogs.ShowError]
  end

  subgraph Api["Core.Api"]
    CUR[IOpenSystem.Current.Integrations]
    RM[IOpenSystem.RemoveIntegration]
    CH[Changed]
  end

  subgraph Core
    O[RemoveIntegrationChange → SoftwareSystem.RemoveIntegration]
    P[(pending: write source's file)]
  end

  WL --> CUR
  WL --> DR
  U --> SEL --> RI --> RM --> O --> P
  O -->|DomainRuleException| ER
  O --> CH --> WL
```
