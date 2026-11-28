# Request: Map a build unit's C# code, from the build unit down to its members

**Source:** reported directly

> I want to generate a visualization of the code in a build unit starting at the build unit level
> drilling down to the methods and other public members on classes involved. This request will
> cover C# only but consideration should be kept for other languages like TypeScript.
>
> Refer to the product discovery notes for guidance.
>
> external packages will be depicted in gray just like in the 006-world-view-external-systems
> request and system owned packages will be likewise depicted in the owned color as set in that
> request as well.
>
> For references to external systems, represent the granularity being called but do not go
> further. For example, if a system-owned method calls a method on an object in an external
> package, show the method in that package but don't try to decompile or anything to go deeper. We
> aren't depicting the architecture of those systems, just the points of interraction with our
> system.
>
> The visualization of the build unit should cover (but not limited to):
> * namespace structure
> * folder structure
> * files
> * classes
> * abstract classes
> * structs
> * interfaces
> * methods
> * properties/fields/other public members
> * constructors
>
> The view of namespace vs folder should be such that the view is toggled between (the user wants
> to see organization via folder or by namespace).
>
> Each level should have a way to drill in to focus only on it's content or expand it in the
> context of it's surrounding stuff to see it's content inside of a grouping but still see the
> stuff outside the group. For example, a class could let you click to drill in and only see the
> methods/public members of the class, but it would also let you, instead, choose to view the class
> alongside the other classes in it's folder but have it expanded to also see the methods/public
> members inside of it. It's the difference between "drill down" and "expand".
>
> To facilitate connections between code nodes, we'll add an integration pattern called "calls"
> which has a source integration point of "reference" that calls a target integration point called
> "target". These allow recursive integrations. The integration points are always present on the
> nodes.
>
> Relationships and calls out to nodes in other build units are allowed. If that other build unit
> is owned, display the build unit as owned but make it a variant of owned (like a slightly darker
> color, maybe). Allow those nodes to be expanded or drilled down into just like the own build
> unit's nodes. Show calls going both to and from external build units and systems in the canvas.
>
> If the generation of code finds a connection to another build unit, and that build unit exists
> and has already had it's own code generated, then make that connection. If it's been generated
> but the connection can't be resolved (i.e. the target method doesn't exist or something like
> that), then show the connection still but show a warning that it doesn't align with the actual
> code that's been found. That warning should show the last time the other build unit has been
> generated/refreshed and contain a button to refresh it. If the target build unit doesn't exist,
> then the adapter should use the code to create the build unit (defaulting the fields needed for
> the build unit to exist so as not to flood the user with prompts). Once/if the build unit exists
> but hasn't been generated, then run the generation for that build unit before continuing on with
> this build unit. This may end up indirectly generating other nested build units recursively;
> that's fine.

**Absolute terms (clarified 2026-11-27):**

- "This request will cover C# **only**": no exceptions. Only C# code is read into namespaces,
  folders, files, types and members. A build unit in any other language (F#, VB, TypeScript, …) is
  shown as a box with nothing inside it. Other languages must still fit later (see the
  non-functional requirements).
- "show the method in that package but **don't** try to decompile or **anything** to go deeper":
  from code the system doesn't own, show only what the system's code touches (a member or type)
  plus the type and namespace that hold it, so it has a place on the map. Nothing else from that
  code is shown or read.
- "**Each** level should have a way to drill in … or expand it": every level that has contents:
  the build unit, a namespace, a folder, a file and a type. Members (methods, properties, fields,
  constructors, …) have nothing inside them yet, so they can't be drilled into or expanded.
- "The integration points are **always** present on the nodes": only on types and members, the
  things that can call or be called. Namespaces, folders, files and build units don't get the new
  "reference" and "target" points.

**Scope:** reading a C# build unit's code into the levels below it (namespaces, folders, files,
types and members) and the calls between them; generating and refreshing a build unit's code on
request; switching between folder and namespace grouping; drilling down and expanding; the
built-in "calls" pattern with its "reference" and "target" points; calls to and from other owned
build units, shown in a darker owned color; calls to code in outside packages, shown in gray with
only the touched items; linking to another build unit's code during generation, including
generating it first, creating it if it's missing, and warning when a link no longer matches its
code. Not in scope: other languages, the logic level, plans, and user-defined patterns or points.

**Words used here:**

- **Generate** (or **refresh**): the C# adapter reads a build unit's code and fills in the levels
  below it. The first time is "generate"; doing it again is "refresh". The product notes call this
  a refresh of the actual state (Q21).
- **Language adapter**: the part of the product that knows how to read one language. This request
  adds the C# adapter, the first one (Q8, Q40).
- **Code node**: anything below a build unit on the map: a namespace, folder, file, type or member.
  The request calls these "code nodes" or "nodes".
- **Type**: a class, abstract class, struct or interface (the request's list), and possibly other
  kinds (OQ5).
- **Member**: something inside a type: a method, property, field, constructor, or other member
  (OQ5).
- **Grouping**: how a build unit's types are organized on the map: **by folder** (the folders and
  files on disk) or **by namespace** (the logical groups the code declares). The user toggles
  between them (Q6).
- **Drill down**: open a box so its own level shows only its contents, as double-clicking a
  component does today.
- **Expand**: open a box in place, so its contents show inside it while everything around it stays
  on the map.
- **Calls**: a new built-in integration pattern. "A calls B" means code in A calls code in B.
- **Reference** / **target**: its built-in source and target integration points, on every type and
  member.
- **Owned build unit**: a build unit of the open system. **The viewed build unit** is the one the
  user drilled into; **other owned build units** are the rest.
- **External package**: code a build unit uses that the open system doesn't own, such as a
  package installed from a package feed or the platform's own libraries. The product notes call
  these "external boxes" (Q47).
- **Owned color**, **darker owned color**, **gray**: how boxes are drawn: very light blue for the
  viewed build unit and everything in it (request 006), a slightly darker light blue for other
  owned build units, and gray for external packages and external systems. Display only, never
  saved.
- **Mismatch warning**: the warning on a link whose far end can't be found in the other build
  unit's code.

**Built-in setup (added to what requests 005 and 006 built):**

| Kind | Name | Icon | On | Automatic | Blocks loops |
|---|---|---|---|---|---|
| Source point | reference | OQ9 | types and members | yes | no |
| Target point | target | OQ9 | types and members | yes | — |
| Pattern | calls: reference → target | — | — | — | no |

**Marks:** A = already in the product. B = in the product, needs to change. C = not in the product
yet.

## Breakdown

1. **How will a build unit's code get into the system?**
   By generating it: the C# adapter reads the build unit's code and fills in the levels below it.
   Today a build unit has nothing below it and no code is ever read. — **C**
   1. **How will the user start generating a build unit's code?**
      From the build unit itself, for example a "Generate code" item in its right-click menu that
      becomes "Refresh code" once it has been generated. Whether there's also a way to refresh
      every build unit at once is open (OQ1). — **C**
   2. **How will the product know which adapter reads a build unit?**
      The product notes say the user picks the adapter when creating a build unit (U2). Only the C#
      adapter exists, so whether the user picks it or the product works it out from the code path
      is open (OQ2). — **C**
   3. **How will the adapter find the build unit's code?**
      From the build unit's code path, inside the system's code location. For C#, the code path
      points to the project file (or a folder holding one); what the adapter accepts is open (OQ2).
      — **B** (the code path exists today but nothing reads it)
      1. **What happens if the code path isn't set, or the code isn't there?**
         Nothing is generated, and the user is told why. A build unit that was generated before
         keeps its last contents and is marked "code not found" (U6). — **C**
   4. **What happens if the build unit's code isn't C#?**
      It isn't read. It stays a box with nothing inside it, and the user is told no adapter can
      read it. — **C**
   5. **What will the adapter read?**
      The build unit's namespaces, folders, files, types (classes, abstract classes, structs,
      interfaces) and members (methods, properties, fields, constructors), and the calls between
      them (3). Other kinds of type and member are open (OQ5), as is whether non-public types and
      members are read (OQ6). — **C**
   6. **How will a generated build unit be kept up to date?**
      Only when the user asks, by refreshing it (Q21). A refresh makes the contents match the code
      exactly: new items are added, items no longer in the code are removed, and calls are found
      again (Q46). Opening a system never reads code. — **C**
   7. **How will users know when a build unit was last generated?**
      Each build unit shows when its code was last generated, or "Never generated" before the
      first time (G8). Today only the system shows a last-refreshed time, and it's always "Never
      refreshed". — **C**
   8. **How will generated contents be kept?**
      As part of the system's actual state, in its system folder, so anyone who opens the folder
      sees them without having the code (Q22). Whether generating counts as unsaved work until
      File → Save, like every other change today, is open (OQ3). — **C**
   9. **Can users change generated code nodes by hand?**
      No. They come from the code, so they can't be added, renamed or removed by hand in the
      actual state; changes to code are planned in plans, which come in a later request (Q41).
      Open for confirmation (OQ4). — **C**

2. **How will users see a build unit's code?**
   By drilling into the build unit's box (double-clicking it, or Open in its right-click menu),
   which shows its own level: its top folders or namespaces, depending on the grouping (2.1). Today
   a build unit can't be opened. — **C**
   1. **How will users choose between folder and namespace grouping?**
      With a toggle on the map. Switching redraws every level below the build unit in the other
      grouping. Where the toggle sits, which grouping is the default, and whether the choice is
      remembered are open (OQ7). — **C**
      1. **What does folder grouping show?**
         Folders, the folders inside them, the files in each folder, the types in each file, and
         the members of each type. — **C**
      2. **What does namespace grouping show?**
         Namespaces, the namespaces inside them, the types in each namespace, and the members of
         each type. Whether files show in this grouping is open (OQ8). — **C**
      3. **What about types split across several files, and types inside other types?**
         Open (OQ8). — **C**
      4. **What about languages where folders and logical groups are the same, like TypeScript?**
         Both groupings show the same thing (Q6). Not built in this request, but nothing here may
         rule it out. — **C**
   2. **How will users drill down?**
      By double-clicking (or picking Open on) any box with contents: a build unit, namespace,
      folder, file or type. Its level shows only its contents. The path above the map grows with
      each step, for example World › system › component › build unit › namespace › type, and
      clicking a step goes back to it. Members can't be drilled into. — **B** (drilling and the
      path exist today down to a component)
   3. **How will users expand?**
      By picking Expand on any box with contents (the exact gesture is open, OQ10). The box grows
      in place on the current level and shows its contents inside it, while everything around it
      stays visible. Several boxes can be expanded at once, and an expanded box's contents can be
      expanded too. Collapse puts it back. Members can't be expanded. — **C**
      1. **How do links show when an expanded box's contents call things outside it?**
         The line runs from the inner box to the box outside. — **C**
      2. **How do calls show when the calling or called node is hidden inside a closed box, or isn't
         on the current level?**
         The product notes say the many lines between the same two boxes roll up into one line,
         with a count (Q42). Whether that applies here, and how a call into or out of a level is
         shown, is open (OQ11). — **C**
   4. **How will users arrange a code level?**
      The same way as the other levels: dragging boxes, linked boxes laid out in layers, and
      View → Fit to View and Reset Layout. Positions aren't saved. — **B**
   5. **How will users tell kinds of types and members apart?**
      Each kind (class, abstract class, struct, interface, method, property, field, constructor,
      …) has its own label or look. What it looks like is open (OQ9). — **C**

3. **How will calls between code nodes get into the system?**
   The adapter finds them while generating, and each one becomes a "calls" link from the calling
   node to the called node. — **C**
   1. **How will the "calls" pattern get into the system?**
      It comes built in to the product, pairing "reference" → "target". It isn't kept in the system
      folder and can't be changed, like "package reference" and "calls out to". — **C**
   2. **How will code nodes get the "reference" and "target" points?**
      They come built in to the product. Every type and member has both automatically, from the
      moment it's generated, and they can't be removed. Namespaces, folders, files and build units
      don't have them. — **C**
      1. **What icon does each point have?**
         Open (OQ9). — **C**
   3. **What counts as a call?**
      The product notes count a method calling a method on another type, or creating an instance of
      it (Q42). Whether using a property or field counts, and whether the other kinds of
      relationship in the notes (inheriting or implementing, holding a reference, using a type in a
      signature) are found too, is open (OQ12). — **C**
   4. **Does "calls" block loops?**
      No. The request says these allow recursive integrations, so A → B → A is allowed. Whether a
      member can be linked to itself (a method calling itself) is open, because today no item can
      be linked to itself (OQ13). — **C**
   5. **What if one node calls another many times?**
      There's at most one link per source point → target point pair from one item to another, as
      today. Whether it shows how many times is open (OQ11). — **B**
   6. **How will users see a call?**
      As a line with an arrowhead from the caller to the node it calls, labeled "calls", like other
      links today. — **B**
   7. **Can users draw or remove "calls" links by hand?**
      Open (OQ14). The product notes say integration points are set by the user, not found in the
      code (Q28); this request finds calls in the code. — **C**

4. **How will calls to and from other owned build units be shown?**
   On the viewed build unit's levels, next to its own nodes. — **C**
   1. **Which build units count as other owned build units?**
      Every build unit of the open system other than the viewed one, in the same component or in
      another component. — **C**
   2. **How are they drawn?**
      In the darker owned color, so they read as owned but not the build unit being viewed. — **C**
   3. **What do they show?**
      Their nodes that the viewed build unit calls or is called by, inside boxes for their type,
      namespace or folder and build unit. They can be expanded or drilled into like the viewed
      build unit's own nodes. Whether expanding one shows only those nodes or all of its contents
      is open (OQ15). — **C**
   4. **Where does drilling into another owned build unit's node lead?**
      Open (OQ15): either on, within the viewed build unit's map, or to that build unit's own
      levels, where it becomes the viewed one. — **C**
   5. **Are calls in both directions shown?**
      Yes. Calls from the viewed build unit's nodes out to other build units, and calls from other
      build units into it, both show on the map. Calls into it can only be known once the other
      build unit has been generated. — **C**

5. **How will links to another build unit's code be made while generating?**
   When the adapter finds that the code calls into another build unit of the open system, what
   happens depends on that build unit. — **C**
   1. **What if that build unit exists and has been generated?**
      The link is made to the called node in it. — **C**
   2. **What if it has been generated but the called node can't be found in it?**
      The link is still made, to a stand-in for the called node (named from the code), and it shows
      a mismatch warning: this link doesn't match the code found in that build unit. The warning
      shows when that build unit was last generated, and has a Refresh button. — **C**
      1. **What does the warning's Refresh button do?**
         It refreshes the other build unit. Afterwards links to it are checked again, and a warning
         whose node is now found goes away. — **C**
   3. **What if it exists but hasn't been generated?**
      It's generated first, then generation of this build unit carries on. That build unit may in
      turn generate others it calls into, and so on. — **C**
      1. **What if a build unit in that chain is already being generated?**
         It isn't generated a second time in the same run; links to it are made once it's done. —
         **C**
      2. **What if one in the chain can't be generated (code not found, or not C#)?**
         Open (OQ16). — **C**
   4. **What if that build unit doesn't exist yet?**
      The adapter adds it from what the code says, filling in its details (ID, name, code path) on
      its own so the user isn't asked anything, then generates it (5.3). — **C**
      1. **Which component does it go in?**
         Open (OQ17). — **C**
      2. **What if the filled-in ID or name is already taken?**
         Open (OQ17). — **C**
      3. **Is a "package reference" link also made between the two build units?**
         Open (OQ18). — **C**
   5. **How does the user find out what was added or generated along the way?**
      Open (OQ19). — **C**

6. **How will calls into external packages be shown?**
   As gray boxes on the map, holding only what the system's code touches. — **C**
   1. **How will external packages get into the system?**
      The adapter adds one while generating, the first time a build unit's code is found to use it,
      and adds what the code touches in it. Nothing in it is read beyond that. — **C**
   2. **What does an external package show?**
      Only the members and types the system's code uses, inside the type and namespace that hold
      them. — **C**
   3. **Can users drill into or expand an external package?**
      Yes, like an owned build unit, but it only ever holds the touched items. — **C**
   4. **Is one external package shared by every build unit that uses it?**
      Open (OQ20), including whether versions are told apart. — **C**
   5. **What happens to an external package no longer used?**
      A refresh removes touched items no longer used, and removes the package when nothing uses it.
      — **C**
   6. **Do the platform's own libraries count as external packages?**
      Open (OQ21). Nearly every type uses them, so they could fill the map. — **C**
   7. **Are external packages hidden by default?**
      The product notes say external boxes are hidden by default, with a button to show them (U7).
      Open whether that applies here (OQ21). — **C**

7. **How will calls to and from external systems be shown?**
   The request asks for calls both to and from external systems on the map. How C# code shows that
   it calls, or is called by, an external system in the world view is open (OQ22). — **C**

8. **How will users tell the viewed build unit, other owned build units and outside code apart?**
   By color: very light blue for the viewed build unit and everything in it, a slightly darker
   light blue for other owned build units, and gray for external packages and external systems. The
   selected, target and not-allowed looks stay a border, as today. The colors are only how the app
   draws boxes; they aren't saved and the user can't set them. — **B** (light blue and gray exist
   today; the darker variant doesn't)

## Domain model

| Concept | Status | Meaning in this request |
|---|---|---|
| Build Unit | documented | Now has contents, generated from its code by an adapter, and a last-generated time. Can be added automatically while generating another build unit. Drilled into to see its code. Drawn light blue when viewed, darker light blue when shown from another build unit's map. |
| Language Adapter | new (in product notes, Q8, Q9) | The part of the product that reads one language's code into the levels below a build unit. The C# adapter is the first. |
| Namespace | new | A logical group of types the code declares; can hold other namespaces. Shown in namespace grouping. |
| Code Folder | new | A folder of the build unit's code on disk; can hold folders and files. Shown in folder grouping. Different from the System Folder. |
| Code File | new | One file of the build unit's code; holds types. Shown in folder grouping (OQ8 for namespace grouping). |
| Type | new | A class, abstract class, struct or interface (others per OQ5). Holds members. Has the "reference" and "target" points. |
| Member | new | Something inside a type: a method, property, field, constructor (others per OQ5). Has the "reference" and "target" points. Nothing below it. |
| External Package | new (in product notes as "external box", Q47) | Code the system uses but doesn't own. Holds only the members and types the system's code touches, with their types and namespaces. Gray. |
| Integration | documented | Now also found from the code: "calls" links between types and members, across build units and components, and into external packages. Can carry a mismatch warning. |
| Integration Pattern | documented | Gains a third built-in pattern, "calls", which doesn't block loops. |
| Source Integration Point | documented | Gains a built-in point "reference" on every type and member. |
| Target Integration Point | documented | Gains a built-in point "target" on every type and member. |
| Actual State | documented | Now also holds each build unit's generated contents, its calls and its last-generated time, and external packages. |
| Component | documented | Can now gain build units added automatically by generation, not only by hand (OQ17). |
| System | documented | Its "every box inside it is light blue" rule changes: other owned build units use a darker variant. |
| Code Location | documented | Unchanged; the adapter reads code from inside it. |
| System Folder | documented | Unchanged; holds the generated contents as part of the actual state. |
| External System | documented | Possibly the end of calls from code (OQ22). Unchanged until that's answered. |
| Grouping, drill down, expand, owned colors, mismatch warning, path above the map | not concepts (display only) | How the app shows things. Never saved, except possibly the grouping choice (OQ7). |

**Watch out:** "folder" now means two things. A Code Folder is a folder of the user's code; the
System Folder is VizArchitect's own folder for a system. "External" also means two things: an
External System is a system in the world view; an External Package is outside code a build unit
uses. The request says "external build units" for other build units in the system; here those are
**other owned build units**, which are owned, not external.

### Behavior

**Generate a build unit's code (1, 5)**
- Relationships: a Language Adapter reads a Build Unit's code from inside the system's Code
  Location and fills in its Namespaces, Code Folders, Code Files, Types and Members, and the
  Integrations between them. The result is part of the Actual State, kept in the System Folder.
- Policies: **only** C# is read; a build unit in another language stays empty. Code is read
  **only** when the user asks. **If** the code isn't found, nothing is generated and earlier
  contents are kept and marked "code not found". Generated nodes **can't** be changed by hand
  (OQ4). A refresh makes contents match the code exactly. A build unit is generated **at most once**
  per run.
- Events: **when** generating finds a call into another build unit that **hasn't** been generated,
  that build unit is generated **first**; **if** it doesn't exist, it's added with filled-in
  details, **then** generated. **Once** generated, the build unit's last-generated time is set.

**See a build unit's code (2)**
- Relationships: a Build Unit holds Code Folders or Namespaces, depending on the grouping; Code
  Folders hold Code Folders and Code Files; Namespaces hold Namespaces and Types; Code Files hold
  Types; Types hold Members.
- Policies: **only** boxes with contents can be drilled into or expanded; Members **can't**. The
  grouping toggle changes **only** how nodes are grouped, not what's in the build unit.
- Events: **when** the user drills into a box, its level shows **only** its contents and the path
  above the map grows. **When** the user expands a box, its contents show inside it and the rest of
  the level stays.

**Find calls (3, 4, 6)**
- Relationships: a "calls" Integration starts from the "reference" point on a calling Type or
  Member and ends at the "target" point on the called Type or Member, following the "calls"
  Integration Pattern. Either end can be in the viewed Build Unit, another owned Build Unit, or an
  External Package.
- Policies: "reference" and "target" are on **every** Type and Member and **only** on them, and
  **can't** be removed. "Calls" **doesn't** block loops. From an External Package, **only** touched
  items and their type and namespace are kept; nothing else is read.
- Events: **when** a call's far end **can't** be found in an already generated build unit, the link
  shows a mismatch warning with that build unit's last-generated time. **When** the user presses
  its Refresh button, that build unit is refreshed and its links are checked again.

**Show ownership (8)**
- Relationships: the viewed Build Unit and its nodes are light blue; other owned Build Units are
  darker light blue; External Packages and External Systems are gray.
- Policies: the colors are **only** how the app draws boxes; they're **not** saved or set by the
  user.

## Domain changes

| Change | Concept | From | Doc updates |
|---|---|---|---|
| Adds | Language Adapter (`Adapters`): the part of the product that reads one language's code into the namespaces or folders, files, types and members below a build unit, and finds the calls between them; C# is the first. | 1, 1.2, 1.4 | `/mich-docs-init-domain-concept "Language Adapter" Adapters` |
| Adds | Namespace (`Map/Code`): a logical group of types that a build unit's code declares, which can hold other namespaces, shown when the map is grouped by namespace. | 2.1.2 | `/mich-docs-init-domain-concept "Namespace" Map/Code` |
| Adds | Code Folder (`Map/Code`): a folder of a build unit's code on disk, which can hold other folders and files, shown when the map is grouped by folder. | 2.1.1 | `/mich-docs-init-domain-concept "Code Folder" Map/Code` |
| Adds | Code File (`Map/Code`): one file of a build unit's code, holding the types written in it. | 2.1.1 | `/mich-docs-init-domain-concept "Code File" Map/Code` |
| Adds | Type (`Map/Code`): a class, abstract class, struct or interface in a build unit's code or touched in an external package, which holds members and can call and be called. | 1.5, 3.2 | `/mich-docs-init-domain-concept "Type" Map/Code` |
| Adds | Member (`Map/Code`): something inside a type, such as a method, property, field or constructor, which can call and be called and has nothing below it. | 1.5, 3.2 | `/mich-docs-init-domain-concept "Member" Map/Code` |
| Adds | External Package (`Map`): code a build unit uses that the open system doesn't own, shown in gray with only the types and members the system's code touches. | 6 | `/mich-docs-init-domain-concept "External Package" Map` |
| Redefines | Build Unit | 1, 2, 4, 5.4 | See below. |
| Redefines | Integration | 3, 4, 5, 6 | See below. |
| Redefines | Integration Pattern | 3.1, 3.4 | See below. |
| Redefines | Source Integration Point | 3.2 | See below. |
| Redefines | Target Integration Point | 3.2 | See below. |
| Redefines | Actual State | 1.6, 1.7, 1.8, 6.1 | See below. |
| Redefines | Component | 5.4.1 | See below. |
| Redefines | System | 8 | See below. |

External System isn't changed yet; OQ22's answer may add a change to it.

**Build Unit** (`map/build-unit.md`):
- **Concept doc**: the description's "Later, an adapter will read the build unit's code into the
  levels below it (Folder / Group, Type, Member); for now a build unit has nothing below it."
  becomes "A language adapter reads the build unit's code into the levels below it when the user
  generates or refreshes it: its namespaces or code folders (the user toggles which), code files,
  types and members, and the calls between them. Only C# is read for now; a build unit in another
  language has nothing below it. The user drills into its box to see them." It adds "A build unit
  can also be added automatically, with filled-in details, when another build unit's code calls
  into it." **Rules** add: "A build unit's contents come only from its code; they can't be added,
  changed or removed by hand.", "A build unit's code is read only when the user generates or
  refreshes it. A refresh makes its contents match the code exactly.", "A build unit shows when its
  code was last generated, or "Never generated".", "If its code can't be found, nothing is
  generated, and contents from before are kept and marked "code not found".", "A build unit in a
  language no adapter reads has nothing below it.", "When generating finds a call into another
  build unit that hasn't been generated, that one is generated first; one that doesn't exist is
  added first, with its details filled in.", "Each build unit is generated at most once per run."
  and "The build unit being viewed is drawn light blue; another owned build unit shown on its map
  is drawn a darker light blue." **Watch out** adds: "The request calls other build units of the
  system "external build units"; they're owned, and aren't External Packages."
- **Related**: add "**has many** [Namespace](code/namespace.md)", "**has many**
  [Code Folder](code/code-folder.md)", "**has many** [Code File](code/code-file.md)", "**has
  many** [Type](code/type.md)", "**is read by** [Language Adapter](../adapters/language-adapter.md)
  — its adapter" and "**uses** [External Package](external-package.md)".
- **`README.md`**: "added by hand with an optional path to its code" becomes "added by hand (or
  automatically when other code calls into it), with a path to its code that a language adapter
  reads into its namespaces or folders, files, types and members".
- **`ontology.ttl`**: update Build Unit's `rdfs:comment` to match the new description. The arrows
  to the new concepts are added with their inits.

**Integration** (`integration/integration.md`):
- **Concept doc**: the description adds "A "calls" link is found in the code, not made by hand: it
  goes from a type or member that calls to the type or member it calls, in the same build unit,
  another build unit of the system, or an external package." **Rules**: "Both ends are build units
  in the same component, or both are systems in the world view" adds "or both are types or members,
  in any build units of the system or in external packages, for "calls"." Add: ""Calls" links come
  from the code, and a refresh finds them again.", "A "calls" link whose far end can't be found in
  an already generated build unit is kept and shows a mismatch warning, with that build unit's
  last-generated time and a Refresh button." Whether "A link can't join an item to itself" still
  holds for "calls" depends on OQ13; whether "calls" links can be made by hand depends on OQ14.
- **Related**: add "**starts at** [Type](../map/code/type.md)", "**ends at**
  [Type](../map/code/type.md)", "**starts at** [Member](../map/code/member.md)" and "**ends at**
  [Member](../map/code/member.md)".
- **`README.md`**: "from a source integration point on one build unit or system to a target
  integration point on another" adds "; "calls" links between types and members are found in the
  code".
- **`ontology.ttl`**: update its `rdfs:comment` to match. The arrows to Type and Member are added
  with their inits.

**Integration Pattern** (`integration/integration-pattern.md`):
- **Concept doc**: "Two patterns come built in" becomes "Three patterns come built in", adding
  "and "calls", which pairs "reference" → "target" between types and members". **Rules** add:
  ""Calls" doesn't block loops, so code may call back into code that calls it."
- **Related**: no change.
- **`README.md`**: '"package reference" and "calls out to" come built in' becomes '"package
  reference", "calls out to" and "calls" come built in'.
- **`ontology.ttl`**: no change.

**Source Integration Point** (`integration/source-integration-point.md`):
- **Concept doc**: the description adds "and "reference" on every type and member automatically".
  **Rules** add: ""reference" is for types and members only." and ""reference" doesn't block
  loops."
- **Related**: add "**is on** [Type](../map/code/type.md) — reference, automatically" and "**is
  on** [Member](../map/code/member.md) — reference, automatically".
- **`README.md`**: add '; "reference" is on every type and member'.
- **`ontology.ttl`**: update its `rdfs:comment` to mention types and members. The arrows are added
  with the Type and Member inits.

**Target Integration Point** (`integration/target-integration-point.md`):
- **Concept doc**: the description adds "and "target" on every type and member automatically".
  **Rules** add: ""target" is for types and members only."
- **Related**: add "**is on** [Type](../map/code/type.md) — target, automatically" and "**is on**
  [Member](../map/code/member.md) — target, automatically".
- **`README.md`**: add '; "target" is on every type and member'.
- **`ontology.ttl`**: update its `rdfs:comment` to mention types and members. The arrows are added
  with the Type and Member inits.

**Actual State** (`map/actual-state.md`):
- **Concept doc**: the description's "Today it's made up of …" adds "each build unit's generated
  contents (namespaces, code folders, code files, types and members) and the calls between them,
  the external packages they use, and when each build unit was last generated". **Rules**: "The
  actual state is refreshed from the code only when the user asks" adds "build unit by build unit".
  Add: "Generated contents come only from the code and can't be changed by hand in the actual
  state." Whether generating is unsaved work until File → Save depends on OQ3.
- **Related**: add "**has many** [External Package](external-package.md)".
- **`README.md`**: no change.
- **`ontology.ttl`**: update its `rdfs:comment` to match. The arrow to External Package is added
  with its init.

**Component** (`map/component.md`):
- **Concept doc**: the description's "A component holds build units" adds ", which the user adds
  by hand or generation adds when code calls into a build unit that doesn't exist yet". **Rules**
  add the answer to OQ17.
- **Related**: "**has many** Build Unit — added by hand on the component's level of the map" adds
  "or by generation".
- **`README.md`**: no change.
- **`ontology.ttl`**: no change.

**System** (`map/system.md`):
- **Concept doc**: **Rules**: "The open system's box, and every box inside it at every level, is
  drawn light blue" adds "; another owned build unit shown on a build unit's map is drawn a darker
  light blue".
- **Related**: no change.
- **`README.md`**: no change.
- **`ontology.ttl`**: no change.

## Non-functional requirements

None are stated outright. These follow clearly from the request and from product decisions already
in context:

- **Fits other languages later:** the levels, words and groupings must work for languages other
  than C#, such as TypeScript, where folders and logical groups are the same (the request; Q6,
  Q11). Nothing about C# may leak into how the map works for every language.
- **No flood of questions:** generating, including adding and generating other build units along
  the way, runs without asking the user anything.
- **Opening stays fast:** opening a system never reads code; code is read only when the user asks
  (Q21).
- **Age is always visible:** each build unit's last-generated time is always visible, and the
  mismatch warning shows the other build unit's (G8).
- **Reviewable without the code:** generated contents in the system folder are enough to see the
  map on a machine without the code (Q22).
- **Shareable folder:** generated contents saved in the system folder must work on any team
  member's machine, with nothing specific to one machine in them.
- **Easy to tell apart:** light blue, darker light blue and gray must be clearly different at a
  glance, and the selected, target and not-allowed borders must stay clear on all three.
- **Readable at size:** a build unit can hold many types and members; drilling down and expanding
  must keep each level readable (the product's core idea).
- **Speed to be measured:** no speed target is set for reading code yet; measure the first version,
  then decide (G2).
- **Runs everywhere:** works the same on Windows, macOS and Linux (D3.3).

## Open questions

- **OQ1** (breakdown 1.1): How does the user start generating? From each build unit's right-click
  menu only, or also a "Refresh all" for the whole system (the product notes' refresh, Q21)? Does
  generating also happen right after a build unit is added or its code path is set?
- **OQ2** (breakdown 1.2, 1.3): Does the user pick the C# adapter for each build unit (U2), or does
  the product work it out from the code path? What must a C# build unit's code path point to: a
  project file, or a folder holding one?
- **OQ3** (breakdown 1.8): Is generating unsaved work until File → Save, like every other change
  today, or is it saved straight away?
- **OQ4** (breakdown 1.9): Confirm that generated code nodes can't be added, renamed or removed by
  hand in the actual state.
- **OQ5** (breakdown 1.5; "but not limited to"): Which other kinds of type and member are shown?
  For example records, enums, delegates, events, indexers, operators and nested types.
- **OQ6** (breakdown 1.5): Are only public types and members shown, or also internal, protected and
  private ones? The request says "public members", but hiding private ones also hides the calls
  that go through them.
- **OQ7** (breakdown 2.1): Where is the folder / namespace toggle, which grouping is the default,
  and is the choice remembered (per user, per system, or not at all)?
- **OQ8** (breakdown 2.1.2, 2.1.3): Do files show in namespace grouping? How is a type split across
  several files (a partial type) shown in folder grouping, and how is a type inside another type
  shown?
- **OQ9** (breakdown 2.5, 3.2.1): What do the kinds of type and member look like (a label, an icon,
  a shape), and what icons do "reference" and "target" have?
- **OQ10** (breakdown 2.3): How does the user expand and collapse a box: a right-click menu item, a
  toggle on the box, a key, or more than one?
- **OQ11** (breakdown 2.3.2, 3.5): When calls are hidden inside closed boxes, do they roll up into
  one line between the visible boxes, with a count (Q42)? How is a call to or from something not on
  the current level shown?
- **OQ12** (breakdown 3.3): What counts as a call: method calls and creating an instance (Q42), and
  also using a property or field? Are the other relationships in the product notes (inheriting or
  implementing, holding a reference, using a type in a signature) found in this request, and if so,
  under which pattern? The request says "relationships and calls".
- **OQ13** (breakdown 3.4): Does "recursive" mean loops between nodes (A → B → A), a member calling
  itself, or both? Today an item can't be linked to itself.
- **OQ14** (breakdown 3.7): Can users draw or remove "calls" links by hand, or do they only come
  from the code?
- **OQ15** (breakdown 4.3, 4.4): When another owned build unit shows on the viewed build unit's
  map, does expanding it show only the nodes this build unit touches, or all its contents? Does
  drilling into it stay on this map or go to that build unit's own levels?
- **OQ16** (breakdown 5.3.2): If a build unit in the chain can't be generated (code not found, or
  not C#), does generation of this build unit carry on, with links to it shown with a warning, or
  stop?
- **OQ17** (breakdown 5.4.1, 5.4.2): Which component does an automatically added build unit go in:
  the same component as the build unit calling into it, or somewhere else (the notes' "module",
  U5)? What happens if the filled-in ID or name is already taken in that component?
- **OQ18** (breakdown 5.4.3): When generating finds that a build unit uses another (a project
  reference), is a "package reference" link made between them automatically?
- **OQ19** (breakdown 5.5): How does the user find out which build units were added or generated
  along the way: a summary after generating, a mark on the boxes, or nothing?
- **OQ20** (breakdown 6.4): Is one external package shared by every build unit that uses it, and
  are different versions of the same package told apart? Where does it appear on the map above the
  build unit's level (for example, on the component's level next to build units)?
- **OQ21** (breakdown 6.6, 6.7): Do the platform's own libraries count as external packages? Are
  external packages hidden by default, with a button to show them, as the product notes say (U7)?
- **OQ22** (breakdown 7): How does C# code show a call to or from an external system in the world
  view? For example, does the user link an external package to an external system, or is it only
  the external package that shows? What does "calls from external systems" mean in code (for
  example, a framework calling the system's code)?

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [ ] C4 every open question has an answer. OQ1 to OQ22 are unanswered; run
  `/mich-clarify-request specs/007-build-unit-code-map`.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

**Fixed while checking:**
- Added System to **Domain changes**: its rule that every box inside the open system is light blue
  changes with the darker owned color (C3).
- Added Component to **Domain changes**: its build units can now be added by generation, not only
  by hand (C3).
- Kept External System out of **Domain changes** and noted that OQ22 may add it (C3).
- Restated "the platform's own libraries" and "package feed" in place of language-specific names
  (C5).
