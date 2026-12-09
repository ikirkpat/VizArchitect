# Flow: Reply (desktop)

Request action **Reply** (11).

```mermaid
flowchart LR
  subgraph View
    A["CommentThreadView: reply box at the bottom, Reply"]
  end
  subgraph VM
    B["CommentThreadViewModel.ReplyCommand (text not blank)"]
    B -->|DomainRuleException, IOException| E[IDialogService.ShowError]
  end
  subgraph Api["Core.Api"]
    C["IOpenSystem.Reply(threadId, text)"]
  end
  A --> B --> C
  C -. NotesChanged .-> D["CommentThreadsViewModel.Reload; open threads stay open; reply box cleared"]
```
