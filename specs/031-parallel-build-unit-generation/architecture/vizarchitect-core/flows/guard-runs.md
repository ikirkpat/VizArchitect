# Flow: two runs kept apart (breakdown 9)

```mermaid
flowchart LR
  subgraph App["App"]
    Req["second generate request"]
  end
  subgraph Core["Core"]
    Begin{"OpenSystem.BeginGenerating:\nIsGenerating? lock held elsewhere?"}
    Refuse["DomainRuleException 'Code is already being generated…'\nor EditLockedException"]
    Go["run (lock + heartbeat held until EndGenerating)"]
  end
  subgraph Children["Read tasks"]
    Kids["only read the user's code; never take the lock or write the system folder"]
  end
  Req --> Begin
  Begin -- yes --> Refuse
  Begin -- no --> Go --> Kids
```
