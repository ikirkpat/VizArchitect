# Flow 4: Open a plan file (request 4, 4.1–4.6)

Runs for File → Open… with a `.vap`, the start-up file, and a file handed over by a double-click.

```mermaid
flowchart TB
  In([.vap from Open…, start-up or handover]) --> Read
  subgraph ViewModels
    Read[AppSessionViewModel.OpenPlanFile CHANGED]
    Same{system open AND IsSystemOf?}
    Dlg[PlanSystemDialogViewModel CHANGED<br/>+ Use the Open System if one is open]
    Which{choice}
    Sw[ConfirmSwitchPlan]
    Lv[UnsavedWorkGuard.ConfirmLeave]
    OSF[OpenSystemFile]
    OPE[OpenPlanShowingErrors]
  end
  subgraph Api[Core.Api]
    PFO[ISystemSessions.PlanFileOf]
    ISO[IOpenSystem.IsSystemOf NEW]
    OPF[IOpenSystem.OpenPlanFile]
  end
  subgraph Core
    Files[(plan file, system folder, recent-plans.json)]
  end
  Read --> PFO --> Files
  PFO -- error --> Err([ShowError, nothing changes])
  PFO --> Same
  Same --> ISO
  Same -- yes --> Sw
  Same -- no --> Dlg --> Which
  Which -- cancel --> Stay([stays as is])
  Which -- open system --> Sw
  Which -- named or other system --> Lv --> OSF
  Sw -- ok --> OPE
  OSF -- shown --> OPE
  OPE --> OPF --> Files
  OPF -- refused --> Err2([ShowError, what was open stays open])
  OPF --> Done([plan shown in every window; joins recent plans if outside the plans folder])
```

`OpenHandedOverFile` now calls `OpenPlanFile` whether or not a system is open (4.6).
