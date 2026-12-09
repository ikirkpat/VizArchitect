# Flow: Delete a note (desktop)

Request action **Delete a note** (14).

```mermaid
flowchart TB
  A["CommentThreadView: Delete on a note (IsMine only)"] --> B{"is it the comment?"}
  B -->|yes| C["IDialogService.ConfirmDeleteThread"]
  C -->|no| X[nothing]
  C -->|yes| D
  B -->|no, a reply| D["IOpenSystem.RemoveNote(threadId, noteId)"]
  D -->|DomainRuleException, IOException| E[IDialogService.ShowError]
  D -. NotesChanged .-> F["Reload: reply gone, or thread and its marker gone"]
```
