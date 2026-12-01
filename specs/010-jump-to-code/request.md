# Request: Jump from a map item to its code in the code editor

**Source:** reported directly

> As an architect, I want to jump from a code node to the actual code in my code editor so that I
> can easily switch between visual and code-based representations of the system.
>
> The action should be in the context menu on the nodes with the shortcut "CTRL+g".
> For namespaces and folders, this action does not apply (don't show it in the context menu)
> For build unites, the file to navigate to will be the file picked as the build unit's code
> location. This action is not applicable if the code location points to a directory.
> For partial classes like in C#, just pick one of the files and jump to that.

**Terms used below**

- **Go to Code**: the new action. Its menu name is a proposal (OQ7).
- **Code node**: the request's word for a box on the map that stands for code: a build unit, code
  file, type or member (and the namespaces and code folders it excludes).
- **Code location / code path**: the request says "the build unit's code location". In the product,
  the system has one **code location** (the repository), and each build unit has a **code path**
  inside it, changed with **Edit Code**. The request means the build unit's code path.
- **Partial class**: a type whose code is split across several files.
- **Ctrl**: Ctrl on Windows and Linux, Cmd on macOS, as for every other shortcut in the product
  (request 002, OQ3).

**Absolute terms:** none found ("all", "any", "every", "none", "no", "always", "never" don't
appear), so no clarification was needed.

## Breakdown

1. **How will the architect start a jump to an item's code?**
   1. **How will they start it from the right-click menu?** A **Go to Code** item, with "Ctrl+G"
      shown next to it, on the right-click menu of each box it applies to (see 1.3). Picking it
      opens the item's code (see 4). **C**
   2. **How will they start it from the keyboard?** Ctrl+G (Cmd+G on macOS) acts on the selected
      box, like Ctrl+E (expand) and Ctrl+H (hide) do today. If nothing is selected, or Go to Code
      doesn't apply to the selected box, nothing happens. **C**
   3. **Which boxes offer it?**
      - Types and members: yes. **C**
      - Code files: yes; it opens the file itself. **C**
      - Build units: yes, but only when the build unit's code path points to a file (such as a C#
        project file). Not when it points to a folder, and not when it has no code path. **C**
      - Namespaces and code folders: no; the item isn't on their menu (the request says so). **A**
        (their menus stay as they are)
      - Systems, external systems and components: no; they aren't code and have no code path of
        their own. **A** (their menus stay as they are)
      1. **What about the types, members and boxes of an external package?** The product only
         keeps what the system's code touches in a package; it has no files for them. Not
         answered (OQ1).
      2. **What about a build unit whose code path, or an item whose file, no longer exists, or a
         system with no code location set on this machine?** Not answered (OQ3).
   4. **On which map levels?** Everywhere those boxes appear: build unit boxes on a component's
      level, and boxes on the code levels below a build unit, including another owned build unit
      and its nodes shown at the edge of the map. **B** (these right-click menus exist today; they
      gain one item)
   5. **How will the architect find out the action and its shortcut exist?** The right-click menu
      shows "Ctrl+G" (Cmd+G on macOS) next to Go to Code, the same way the File menu shows its
      shortcuts. **C**
2. **How will the product know which file an item's code is in?**
   1. **For a build unit?** Its code path, which is kept relative to the system's code location.
      **A**
   2. **For a code file?** The file itself, found from its place in the build unit's folders. **B**
      (the product shows the file today but doesn't open it)
   3. **For a type?** The file it's written in. For a partial class, the first of its files, the
      same one the map already shows it under when grouped by folder. This must work whichever way
      the map is grouped (by namespace or by folder). **C**
   4. **For a member?** The file it's written in. For a member of a partial class, the file that
      member is actually written in, which may not be the type's first file. **C**
   5. **Where in the file?** Not answered: open the file at the line where the type or member is
      declared, or just open the file (OQ2). A code file and a build unit's file open at the top.
   6. **How will the product learn where each type and member is written?** The language adapter
      notes each type's and member's file (and place in it, if OQ2 says so) when it generates or
      refreshes a build unit, and keeps it with the build unit's generated contents. **C**
      1. **What about build units generated before this change, or code that changed since the last
         generate?** The noted place may be missing or out of date. Not answered (OQ4).
3. **How will the file's full place on this machine be worked out?** From the code location the
   system uses on this machine, plus the path inside it from step 2. **A** (the product already
   works this out to read the code)
   1. **What if this machine has no code location set for the system?** Not answered (OQ3).
4. **How will the file open in the architect's code editor?**
   1. **Which editor?** Not answered (OQ5): the computer's default app for the file, or an editor
      the architect picks, kept on this machine. Opening at a line (OQ2) needs the product to
      know which editor it's talking to.
   2. **If the architect picks the editor, how will they pick it?** Depends on OQ5. If it's a
      choice, it's kept on this machine only, like the machine's own code location, since each
      person's editor is installed on their own machine. **C**
   3. **What happens if the file can't be opened (missing file, editor not found)?** The architect
      is told why, and nothing else changes. **C**
5. **How does a jump affect the open system?** It doesn't. Go to Code only reads; it never
   changes the system or the code, never counts as unsaved work, and works while another app holds
   the edit lock and the desktop app is read-only. **A** (read-only mode exists; Go to Code follows
   its rules)
6. **Will the command-line app offer the same thing?** The request is about the right-click menu
   only. Not answered whether the command-line app should also tell an agent where an item's code
   is (OQ6).

## Domain model

### Concepts

| Concept | Status |
|---|---|
| Architect (the user) | documented as the product's user |
| Build Unit (and its code path) | documented |
| Code File | documented |
| Type | documented |
| Member | documented |
| Namespace | documented |
| Code Folder | documented |
| Component | documented |
| System | documented |
| External System | documented |
| External Package | documented |
| Language Adapter | documented |
| Code Location | documented |
| Edit Lock | documented |
| Code Editor | **new**: the app on the architect's machine where they read and change code |

### Behavior

**Go to Code from a menu or with Ctrl+G** (1)
- Relationships: the architect asks a build unit, code file, type or member to show its code; the
  product opens that item's file in the architect's Code Editor.
- Policies: offered **only** on build units, code files, types and members; **not** on namespaces,
  code folders, components, systems or external systems. A build unit offers it **only if** its
  code path points to a file. Ctrl+G does something **only if** the selected box offers Go to
  Code. Ctrl means Cmd on macOS.
- Events: **when** the architect picks Go to Code or presses Ctrl+G on a selected box, the editor
  opens the file.

**Find the item's file** (2, 3)
- Relationships: a build unit's file is its code path, inside the Code Location; a code file is
  itself; a type and a member are each written in a code file.
- Policies: a partial class goes to its first file, the one the map shows it under; a member goes
  to the file it's written in. The full place on disk comes **according to** the code location the
  system uses on this machine.
- Events: **when** the language adapter generates or refreshes a build unit, it notes where each
  type and member is written.

**Open the file in the editor** (4)
- Relationships: the Code Editor opens a code file, or a build unit's file.
- Policies: if the file can't be opened, the architect is told why. Which editor, and whether it
  opens at a line, are open (OQ2, OQ5).
- Events: **after** the editor opens, the map stays as it was.

**Read-only safe** (5)
- Relationships: Go to Code reads the System and its Code Location; it doesn't touch the Edit Lock.
- Policies: it **never** changes the system or the code, so it's **never** unsaved work and is
  allowed while the system is read-only.

## Domain changes

| Change | Concept | From | Doc updates |
|---|---|---|---|
| Adds | Code Editor (`Tools`): the app on the architect's machine where they read and change code, which the product opens a build unit's, code file's, type's or member's file in when they go to its code. | 4 | `/mich-docs-init-domain-concept "Code Editor" Tools` |
| Redefines | Type | 2.3, 2.6 | See below. |
| Redefines | Member | 2.4, 2.6 | See below. |
| Redefines | Code File | 2.2, 2.4 | See below. |
| Redefines | Build Unit | 1.3, 2.1 | See below. |
| Redefines | Language Adapter | 2.6 | See below. |

`Tools` is a new domain area; the init creates its folder and its entry in `README.md`.

**Type** (`map/code/type.md`):
- **Concept doc**: the description adds "Each type knows the file it's written in, whichever way
  the map is grouped, so the architect can go to its code." **Rules** add: "A type is written in
  one code file; a type split across several files counts as written in the first of them, the
  same one it's shown under." and "Go to Code opens the type's file in the architect's code
  editor." (plus "at the line where it's declared" if OQ2 says so).
- **Related**: "**is part of** Code File — when grouped by folder" becomes "**is part of**
  [Code File](code-file.md) — the one it's written in (the first, if split); shown under it when
  grouped by folder". Add "**is opened in** [Code Editor](../../tools/code-editor.md)".
- **`README.md`**: no change.
- **`ontology.ttl`**: no change to the class; the arrow to Code Editor is added with its init.

**Member** (`map/code/member.md`):
- **Concept doc**: the description adds "Each member knows the file it's written in, so the
  architect can go to its code." **Rules** add: "A member is written in one code file, which for a
  type split across several files may not be the file its type is shown under." and "Go to Code
  opens the member's file in the architect's code editor." (plus "at the line where it's declared"
  if OQ2 says so).
- **Related**: add "**is written in** [Code File](code-file.md)" and "**is opened in**
  [Code Editor](../../tools/code-editor.md)".
- **`README.md`**: no change.
- **`ontology.ttl`**: add `:codeFileHasMembers` (`rdfs:label "has many"`, domain `:CodeFile`,
  range `:Member`).

**Code File** (`map/code/code-file.md`):
- **Concept doc**: **Rules** add "Go to Code opens the file in the architect's code editor."
- **Related**: add "**has many** [Member](member.md) — the ones written in it" and "**is opened
  in** [Code Editor](../../tools/code-editor.md)".
- **`README.md`**: no change.
- **`ontology.ttl`**: `:codeFileHasMembers` above; the arrow to Code Editor is added with its init.

**Build Unit** (`map/build-unit.md`):
- **Concept doc**: **Rules** add "Go to Code opens the file the code path points to in the
  architect's code editor. It isn't offered when the code path points to a folder or isn't set."
- **Related**: add "**is opened in** [Code Editor](../tools/code-editor.md) — the file its code
  path points to".
- **`README.md`**: no change.
- **`ontology.ttl`**: no change to the class; the arrow to Code Editor is added with its init.

**Language Adapter** (`adapters/language-adapter.md`):
- **Concept doc**: the description adds "It also notes the file each type and member is written
  in" (plus "and the line" if OQ2 says so).
- **Related**: no change.
- **`README.md`**: no change.
- **`ontology.ttl`**: update `:LanguageAdapter`'s `rdfs:comment` to say it also notes where each
  type and member is written.

## Non-functional requirements

- **Feels immediate** (implied by "easily switch"): the editor should open as soon as the architect
  picks Go to Code or presses Ctrl+G, without waiting for the code to be read again.
- **Runs everywhere** (product-wide, request 002): the menu item and shortcut work on Windows,
  Linux and macOS, with Cmd instead of Ctrl on macOS.
- **Safe to use read-only**: anyone who can view the system can go to its code, including while
  another app holds the edit lock. It never changes the system or the code.

## Open questions

- **OQ1** (breakdown 1.3.1): Should Go to Code show on an external package's box, types and
  members? The product has no files for them (it only keeps what the system's code touches).
  Suggested: don't show it.
- **OQ2** (breakdown 2.5): For a type or member, should the editor open at the line where it's
  declared, or just open its file at the top? Suggested: at the line, since "jump to the actual
  code" reads that way. This decides whether the product must note lines when generating.
- **OQ3** (breakdown 1.3.2, 3.1, 4.3): When the item's file, or a build unit's code path, doesn't
  exist on disk, or this machine has no code location set for the system, should Go to Code be
  hidden, or shown and explain the problem when picked? Suggested: show it, and when picked say
  "code not found" (or "no code location set", pointing to Edit → Edit System Code Location). A
  build unit's code path that doesn't exist can't be told apart from a folder, so it would be
  shown.
- **OQ4** (breakdown 2.6.1): Build units generated before this change don't know where their
  types and members are written, and code changed since the last generate may have moved. What
  should Go to Code do then? Suggested: go to the noted place; if none is noted yet, open the
  file the map shows (or say a refresh is needed) and suggest refreshing the build unit.
- **OQ5** (breakdown 4.1, 4.2): Which code editor opens the file? Options: (a) the computer's
  default app for that kind of file (simple, but usually can't jump to a line); (b) an editor the
  architect picks once per machine, such as VS Code, Rider or Visual Studio, kept on this machine
  only; (c) (b), falling back to (a) until one is picked. Suggested: (c). If an editor is picked,
  where does the architect pick it (for example an Edit → Code Editor… menu item)?
- **OQ6** (breakdown 6): Should the command-line app also tell an agent where an item's code is
  (file, and line if OQ2), so agents can jump too? Suggested: not in this request.
- **OQ7** (breakdown 1.1): What should the menu item say? Suggested: "Go to Code". The build
  unit menu already has "Edit Code", which changes the code path, so the two names sit side by
  side; "Open in Editor" is an alternative that avoids that.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [ ] C4 every open question has an answer. OQ1–OQ7 are unanswered; run `/mich-clarify-request`.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

**Fixed while checking:** C2: added External System and Edit Lock to the domain model, since the
breakdown names them. C3: added Language Adapter as a redefined concept, since it now notes where
each type and member is written.
