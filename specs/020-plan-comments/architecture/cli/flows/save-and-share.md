# Flow: Save and share notes (command line)

Request action **Save and share notes** (2), command-line side.

```mermaid
flowchart LR
  A["any comment write"] --> B["Core PlanNotes → PlanFileRetry: reread threads, write, retry if the desktop wrote meanwhile"]
  C["any plan change command (holds the edit lock)"] --> D["Save → WritePlan keeps the threads on disk"]
  E["plan copy"] --> F["file copied as is: threads come along"]
```
