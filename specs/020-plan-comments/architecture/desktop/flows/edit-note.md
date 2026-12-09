# Flow: Edit a note (desktop)

Request action **Edit a note** (13).

```mermaid
flowchart LR
  A["CommentThreadView: Edit on a note (IsMine only)"] --> B["NoteViewModel edit mode: text box with the raw Markdown"]
  B -->|Save| C["NoteViewModel.SaveEditCommand"]
  C --> D["IOpenSystem.EditNote(threadId, noteId, text)"]
  C -->|DomainRuleException, IOException| F[IDialogService.ShowError, stays in edit mode]
  D -. NotesChanged .-> E["Reload: note shows 'edited' and when"]
```
