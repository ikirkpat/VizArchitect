# Flow: Start a thread (desktop)

Request action **Start a thread** (5–8).

```mermaid
flowchart TB
  subgraph View["Views / Map"]
    A["right-click: box, line, selection or empty space"] --> B["MapCanvas opens BoxMenu / LineMenu / MapMenu"]
  end
  subgraph VM["ViewModels"]
    C["CommentMenu item 'Comment' (plan open)"] --> D["place: OnItems(TargetOf each selected) or InsideOf(ThreadView.Scope) or InsideWorld"]
    D --> E["IDialogService.AskComment(CommentDialogViewModel)"]
    E -->|cancel| F[nothing kept]
    E -->|ok| G["CommentThreadsViewModel.Start(place)"]
    G -->|DomainRuleException, IOException| H[IDialogService.ShowError]
  end
  subgraph Api["Core.Api"]
    I["IOpenSystem.StartThread(place, text)"]
  end
  B --> C
  G --> I
  I -. NotesChanged .-> J["CommentThreadsViewModel.Reload → ThreadsOn"] --> K["MapCanvas draws the new marker"]
```
