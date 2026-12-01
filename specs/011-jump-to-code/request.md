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

- **Open in Editor**: the new action's name on the right-click menu (OQ7).
- **Code node**: the request's word for a box on the map that stands for code: a build unit, code
  file, type or member (and the namespaces and code folders it excludes).
- **Code location / code path**: the request says "the build unit's code location". In the product,
  the system has one **code location** (the repository), and each build unit has a **code path**
  inside it, changed with **Edit Code**. The request means the build unit's code path.
- **Partial class**: a type whose code is split across several files.
- **Where it's written**: the file a type or member is in, and the line where it's declared.
- **Ctrl**: Ctrl on Windows and Linux, Cmd on macOS, as for every other shortcut in the product
  (request 002, OQ3).

**Absolute terms:** none found ("all", "any", "every", "none", "no", "always", "never" don't
appear), so no clarification was needed.

## Breakdown

Marks: **A** already in the product, **B** in the product but needs to change, **C** not in the
product.

1. **How will the architect start a jump to an item's code?**
   1. **How will they start it from the right-click menu?** An **Open in Editor** item, with
      "Ctrl+G" shown next to it, on the right-click menu of each box it applies to (see 1.3).
      Picking it opens the item's code (see 4). **C**
   2. **How will they start it from the keyboard?** Ctrl+G (Cmd+G on macOS) acts on the selected
      box, like Ctrl+E (expand) and Ctrl+H (hide) do today. If nothing is selected, or Open in
      Editor isn't offered on the selected box, nothing happens. **C**
   3. **Which boxes offer it?**
      - Types and members of the system's own build units: yes. **C**
      - Code files: yes; the file opens at the top. **C**
      - Build units: yes, when the build unit's code path points to a file (such as a C# project
        file), or to something that doesn't exist on disk (OQ3). Not when it points to a folder,
        and not when it has no code path. The file opens at the top. **C**
      - Namespaces and code folders: no; the item isn't on their menu (the request says so). **A**
        (their menus stay as they are)
      - Systems, external systems and components: no; they aren't code and have no code path of
        their own. **A** (their menus stay as they are)
      1. **What about an external package's box, types and members?** No; the product has no files
         for them, so the item isn't on their menu (OQ1). **A** (their menus stay as they are)
      2. **What about an item whose file is missing, or a system with no code location set on this
         machine?** The item is still offered; picking it explains the problem (see 4.4) (OQ3).
         **C**
   4. **On which map levels?** Everywhere those boxes appear: build unit boxes on a component's
      level, and boxes on the code levels below a build unit, including another owned build unit
      and its nodes shown at the edge of the map. **B** (these right-click menus exist today; they
      gain one item)
   5. **How will the architect find out the action and its shortcut exist?** The right-click menu
      shows "Ctrl+G" (Cmd+G on macOS) next to Open in Editor, the same way the File menu shows its
      shortcuts. **C**
2. **How will the product know where an item's code is written?**
   1. **For a build unit?** Its code path, which is kept relative to the system's code location.
      **A**
   2. **For a code file?** The file itself, found from its place in the build unit's folders. **B**
      (the product shows the file today but doesn't open it)
   3. **For a type?** The file it's written in and the line where it's declared (OQ2). For a
      partial class, the first of its files, the same one the map already shows it under when
      grouped by folder. This works whichever way the map is grouped (by namespace or by folder).
      **C**
   4. **For a member?** The file it's written in and the line where it's declared (OQ2). For a
      member of a partial class, the file that member is actually written in, which may not be the
      type's first file. **C**
   5. **How will the product learn where each type and member is written?** The language adapter
      notes each type's and member's file and line when it generates or refreshes a build unit, and
      keeps them with the build unit's generated contents. **C**
      1. **What if nothing is noted yet, because the build unit was generated before this change?**
         Nothing opens. The architect is told the build unit must be refreshed first, so its code
         is read again (OQ4). **C**
      2. **What if the code changed since the last generate?** The noted file and line are used as
         they are, so the editor may land a little off until the build unit is refreshed (OQ4).
         **C**
3. **How will the file's full place on this machine be worked out?** From the code location the
   system uses on this machine, plus the path inside it from step 2. **A** (the product already
   works this out to read the code)
4. **How will the file open in the architect's code editor?**
   1. **Which editor?** The code editor the architect picked on this machine, opened at the file
      and line. Until they pick one, the computer's default app for that kind of file opens it, at
      the top only (OQ5). **C**
   2. **How will the architect pick their code editor?** From an **Edit → Code Editor…** menu
      item, which lists known editors (VS Code, Rider, Visual Studio) and **Other…**, where they say
      how to start another editor with a file and line. The pick is kept on this machine only, like
      the machine's own code location, since each person's editor is installed on their own
      machine (OQ5). **C**
   3. **How will they find out they can pick one?** The first time Open in Editor uses the
      computer's default app on this machine, a hint says the file opened at the top, and that
      picking a code editor (with a way to open Edit → Code Editor…) lets it open at the line
      (OQ5). **C**
   4. **What happens if the file can't be opened?** Nothing opens and the architect is told why
      (OQ3):
      - **No code location set on this machine:** "No code location set", pointing to Edit → Edit
        System Code Location.
      - **File not found** (or a build unit's code path not found): "Code not found".
      - **Nothing noted yet for a type or member:** the build unit must be refreshed first (2.5.1).
      - **The picked editor can't be started:** the editor couldn't be opened, pointing to Edit →
        Code Editor….
      **C**
5. **How does a jump affect the open system?** It doesn't. Open in Editor only reads; it never
   changes the system or the code, never counts as unsaved work, and works while another app holds
   the edit lock and the desktop app is read-only. Picking a code editor isn't part of the system
   either, so it never counts as unsaved work. **A** (read-only mode exists; Open in Editor follows
   its rules)
6. **How will an agent using the command-line app find an item's code?** The command-line app's
   reads that list a build unit's contents also give, for each item, where it's written: for a
   type or member, its file and line; for a code file, its file; for a build unit, the file its
   code path points to. The file is given as a full path on this machine and as a path inside the
   code location (OQ6). The command-line app doesn't open an editor. **B** (the reads exist; they
   gain where each item is written)
   1. **What if that can't be given?** The item says why instead, for the same reasons as 4.4
      (no code location set, code not found, refresh needed), in the command-line app's fixed
      answer shape. **C**

## Domain model

### Concepts

| Concept | Status |
|---|---|
| Architect (the user) | documented as the product's user |
| Agent (using the command-line app) | documented as a user of the command-line app (request 009) |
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

**Open in Editor from a menu or with Ctrl+G** (1)
- Relationships: the architect asks a build unit, code file, type or member to show its code; the
  product opens that item's file in the architect's Code Editor.
- Policies: offered **only** on build units, code files, types and members of the system's own
  build units; **not** on namespaces, code folders, components, systems, external systems or
  anything in an external package. A build unit offers it **only if** its code path is set and
  doesn't point to a folder. Ctrl+G does something **only if** the selected box offers Open in
  Editor. Ctrl means Cmd on macOS.
- Events: **when** the architect picks Open in Editor or presses Ctrl+G on a selected box, the
  editor opens the file.

**Note where code is written** (2)
- Relationships: the Language Adapter notes, for each Type and Member, the Code File it's written
  in and its line. A build unit's file is its code path, inside the Code Location; a code file is
  itself.
- Policies: a partial class counts as written in its first file, the one the map shows it under; a
  member counts as written in its own file. **If** nothing is noted for a type or member, the build
  unit must be refreshed before its code can be opened. Noted places are used as they are until the
  next refresh.
- Events: **when** the language adapter generates or refreshes a build unit, it notes where each
  type and member is written.

**Open the file in the editor** (3, 4)
- Relationships: the Code Editor opens a code file, or a build unit's file, at a line. The full
  place on disk comes from the System's Code Location on this machine.
- Policies: the picked Code Editor opens the file at the line; **if** none is picked, the
  computer's default app opens it at the top. **If** the file can't be opened, nothing opens and
  the architect is told why.
- Events: **the first time** the default app is used on this machine, a hint suggests picking a
  code editor. **After** the editor opens, the map stays as it was.

**Pick a code editor** (4.2)
- Relationships: the architect picks one Code Editor for this machine.
- Policies: kept on this machine **only**; **never** part of the system, so **never** unsaved
  work. The architect can change it at any time.
- Events: **when** they pick one, every later Open in Editor uses it.

**Tell an agent where code is** (6)
- Relationships: the command-line app's read of a build unit's contents gives, for each Build
  Unit, Code File, Type and Member, the file (and, for types and members, the line) it's written
  in.
- Policies: the file is given both as a full path on this machine and as a path inside the Code
  Location. **If** it can't be given, the item says why, in the fixed answer shape. The
  command-line app **never** opens an editor.

**Read-only safe** (5)
- Relationships: Open in Editor reads the System and its Code Location; it doesn't touch the Edit
  Lock.
- Policies: it **never** changes the system or the code, so it's **never** unsaved work and is
  allowed while the system is read-only.

## Domain changes

| Change | Concept | From | Doc updates |
|---|---|---|---|
| Adds | Code Editor (`Tools`): the app on the architect's machine where they read and change code, picked once per machine (or the computer's default app until they do), which the product opens a build unit's, code file's, type's or member's file in, at the line where it's written. | 4 | `/mich-docs-init-domain-concept "Code Editor" Tools` |
| Redefines | Type | 2.3, 2.5, 6 | See below. |
| Redefines | Member | 2.4, 2.5, 6 | See below. |
| Redefines | Code File | 2.2, 2.4, 6 | See below. |
| Redefines | Build Unit | 1.3, 2.1, 6 | See below. |
| Redefines | Language Adapter | 2.5 | See below. |

`Tools` is a new domain area; the init creates its folder and its entry in `README.md`.

**Type** (`map/code/type.md`):
- **Concept doc**: the description adds "Each type knows where it's written, its file and the line
  where it's declared, whichever way the map is grouped, so the architect can open it in their code
  editor." **Rules** add: "A type is written in one code file; a type split across several files
  counts as written in the first of them, the same one it's shown under.", "Open in Editor opens
  the type's file at the line where it's declared. If the build unit hasn't been refreshed since
  types started noting where they're written, it must be refreshed first." and "Where a type is
  written is noted only when its build unit is generated or refreshed."
- **Related**: "**is part of** Code File — when grouped by folder" becomes "**is part of**
  [Code File](code-file.md) — the one it's written in (the first, if split); shown under it when
  grouped by folder". Add "**is opened in** [Code Editor](../../tools/code-editor.md)".
- **`README.md`**: no change.
- **`ontology.ttl`**: no change to the class; the arrow to Code Editor is added with its init.

**Member** (`map/code/member.md`):
- **Concept doc**: the description adds "Each member knows where it's written, its file and the
  line where it's declared, so the architect can open it in their code editor." **Rules** add: "A
  member is written in one code file, which for a type split across several files may not be the
  file its type is shown under.", "Open in Editor opens the member's file at the line where it's
  declared. If the build unit hasn't been refreshed since members started noting where they're
  written, it must be refreshed first." and "Where a member is written is noted only when its build
  unit is generated or refreshed."
- **Related**: add "**is written in** [Code File](code-file.md)" and "**is opened in**
  [Code Editor](../../tools/code-editor.md)".
- **`README.md`**: no change.
- **`ontology.ttl`**: add `:codeFileHasMembers` (`rdfs:label "has many"`, domain `:CodeFile`,
  range `:Member`).

**Code File** (`map/code/code-file.md`):
- **Concept doc**: **Rules** add "Open in Editor opens the file at the top in the architect's code
  editor."
- **Related**: add "**has many** [Member](member.md) — the ones written in it" and "**is opened
  in** [Code Editor](../../tools/code-editor.md)".
- **`README.md`**: no change.
- **`ontology.ttl`**: `:codeFileHasMembers` above; the arrow to Code Editor is added with its init.

**Build Unit** (`map/build-unit.md`):
- **Concept doc**: **Rules** add "Open in Editor opens the file the code path points to, at the
  top, in the architect's code editor. It isn't offered when the code path points to a folder or
  isn't set."
- **Related**: add "**is opened in** [Code Editor](../tools/code-editor.md) — the file its code
  path points to".
- **`README.md`**: no change.
- **`ontology.ttl`**: no change to the class; the arrow to Code Editor is added with its init.

**Language Adapter** (`adapters/language-adapter.md`):
- **Concept doc**: the description adds "It also notes where each type and member is written: its
  file and the line where it's declared."
- **Related**: no change.
- **`README.md`**: "reads one language's code into the namespaces or folders, files, types and
  members below the build unit, and finds the links between them" adds ", and notes where each type
  and member is written".
- **`ontology.ttl`**: update `:LanguageAdapter`'s `rdfs:comment` to match the new `README.md`
  entry.

## Non-functional requirements

- **Feels immediate** (implied by "easily switch"): the editor should open as soon as the architect
  picks Open in Editor or presses Ctrl+G, without waiting for the code to be read again.
- **Runs everywhere** (product-wide, request 002): the menu item, shortcut and editor pick work on
  Windows, Linux and macOS, with Cmd instead of Ctrl on macOS.
- **Safe to use read-only**: anyone who can view the system can open its code, including while
  another app holds the edit lock. It never changes the system or the code.
- **Readable by an agent** (product-wide, request 009): where an item is written, and why it can't
  be given, come in the command-line app's fixed, documented answer shape.

## Open questions

- **OQ1** (breakdown 1.3.1): Should Open in Editor show on an external package's box, types and
  members? The product has no files for them (it only keeps what the system's code touches).
  Suggested: don't show it.
  - **Answer:** Don't show it.
- **OQ2** (breakdown 2.3, 2.4): For a type or member, should the editor open at the line where
  it's declared, or just open its file at the top? Suggested: at the line.
  - **Answer:** Open at the line. Code files and build unit files open at the top.
- **OQ3** (breakdown 1.3.2, 4.4): When the item's file, or a build unit's code path, doesn't
  exist on disk, or this machine has no code location set for the system, should Open in Editor be
  hidden, or shown and explain the problem when picked? Suggested: show it and explain.
  - **Answer:** Show it, and when picked say "code not found" or "no code location set", pointing
    to Edit → Edit System Code Location. A build unit's code path that doesn't exist is shown too,
    since it can't be told apart from a folder.
- **OQ4** (breakdown 2.5.1, 2.5.2): Build units generated before this change don't know where
  their types and members are written, and code changed since the last generate may have moved.
  What should Open in Editor do then? Suggested: best effort, and suggest a refresh.
  - **Answer:** Require a refresh: if nothing is noted, open nothing and tell the architect to
    refresh the build unit first. (Code that moved since the last generate isn't detected; the
    noted file and line are used as they are.)
- **OQ5** (breakdown 4.1, 4.2, 4.3): Which code editor opens the file, and where does the
  architect pick it? Suggested: an editor picked once per machine, falling back to the computer's
  default app until one is picked, from an Edit → Code Editor… menu item.
  - **Answer:** An editor picked once per machine (VS Code, Rider, Visual Studio, or Other…), kept
    on this machine only, with the computer's default app (top of file only) until one is picked.
    It's picked from Edit → Code Editor…, and a hint on first use of the default app suggests
    picking one.
- **OQ6** (breakdown 6): Should the command-line app also tell an agent where an item's code is
  (file, and line), so agents can jump too? Suggested: not in this request.
  - **Answer:** Yes, include it.
- **OQ7** (breakdown 1.1): What should the menu item say? Suggested: "Go to Code".
  - **Answer:** "Open in Editor", so it isn't mistaken for the build unit menu's "Edit Code".

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

**Fixed while checking:** C2: added Agent, since breakdown 6 names it. C3: the Language Adapter's
`README.md` entry now changes too, since it notes where each type and member is written.
