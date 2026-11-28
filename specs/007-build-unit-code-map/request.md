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
  "reference" and "target" points. (The inheritance points added by OQ23 are on types only.)

**Clarified (2026-11-27):** OQ1 to OQ26 are answered; see **Open questions**. The main effects:
only public types and members are shown, with calls through hidden members credited to the public
caller (OQ6, OQ24); inheritance is found too, as two more built-in patterns, "inherits" and
"implements" (OQ12, OQ23, OQ25); connecting code to external systems is left for a later request
(OQ22).

**Scope:** reading a C# build unit's public code into the levels below it (namespaces, folders,
files, types and members), and the calls and inheritance between them; generating and refreshing
code from a build unit's menu, for the whole system, and (after confirming) when a build unit is
added or its code path is set; switching between namespace and folder grouping; drilling down and
expanding; the built-in "calls", "inherits" and "implements" patterns and their points; calls to
and from other owned build units, shown in a darker owned color; external packages in gray with
only the touched items; linking to another build unit's code during generation, including
generating it first, adding it if it's missing, and warning when a link no longer matches its code.
Not in scope: other languages, non-public types and members, connecting code to external systems
(OQ22), holding a reference and using a type in a signature (Q42), the logic level, plans, and
user-defined patterns or points.

**Words used here:**

- **Generate** (or **refresh**): the C# adapter reads a build unit's code and fills in the levels
  below it. The first time is "generate"; doing it again is "refresh". The product notes call this
  a refresh of the actual state (Q21).
- **Language adapter**: the part of the product that knows how to read one language. The user
  picks one for each build unit (U2). This request adds the C# adapter, the first one (Q8, Q40).
- **Code node**: anything below a build unit on the map: a namespace, folder, file, type or member.
- **Type**: a class, abstract class, struct, interface, record, enum or delegate, including one
  declared inside another type (OQ5).
- **Member**: something inside a type: a method, property, field, constructor, event, indexer,
  operator, or an enum's value (OQ5).
- **Public**: visible to code outside its build unit. Only public types and members are shown
  (OQ6).
- **Grouping**: how a build unit's types are organized on the map: **by namespace** (the logical
  groups the code declares, the default) or **by folder** (the folders and files on disk). The user
  toggles between them in the View menu (Q6, OQ7).
- **Drill down**: open a box so its own level shows only its contents, as double-clicking a
  component does today.
- **Expand**: open a box in place, so its contents show inside it while everything around it stays
  on the map.
- **Calls**: a new built-in integration pattern. "A calls B" means code in A calls code in B.
- **Inherits**: a new built-in integration pattern. "A inherits B" means class A has base class B,
  or interface A extends interface B (OQ25).
- **Implements**: a new built-in integration pattern. "A implements B" means class or struct A
  implements interface B.
- **Owned build unit**: a build unit of the open system. **The viewed build unit** is the one the
  user drilled into; **other owned build units** are the rest.
- **External package**: code a build unit uses that the open system doesn't own, such as a package
  installed from a package feed, or the platform's own libraries. One per package and version
  (OQ20). The product notes call these "external boxes" (Q47).
- **Platform libraries**: the libraries that come with the language's platform, which nearly all
  code uses. They're external packages, hidden by default (OQ21).
- **Owned color**, **darker owned color**, **gray**: how boxes are drawn: very light blue for the
  viewed build unit and everything in it (request 006), a slightly darker light blue for other
  owned build units, and gray for external packages and external systems. Display only, never
  saved.
- **Mismatch warning**: the warning on a link whose far end can't be found in the other build
  unit's code.
- **New mark**: a mark on a build unit that generating added or generated along the way, which
  goes away when the system is closed (OQ19).

**Built-in setup (added to what requests 005 and 006 built):**

| Kind | Name | Icon | On | Automatic | Blocks loops |
|---|---|---|---|---|---|
| Source point | reference | call (new) | types and members | yes | no |
| Target point | target | call (new) | types and members | yes | — |
| Pattern | calls: reference → target | — | — | — | no |
| Source point | derived | inherits (new) | types | yes | yes |
| Target point | base | inherits (new) | types | yes | — |
| Pattern | inherits: derived → base | — | — | — | yes |
| Source point | type | implements (new) | types | yes | yes |
| Target point | interface | implements (new) | types | yes | — |
| Pattern | implements: type → interface | — | — | — | yes |

**Marks:** A = already in the product. B = in the product, needs to change. C = not in the product
yet.

## Breakdown

1. **How will a build unit's code get into the system?**
   By generating it: the build unit's language adapter reads its code and fills in the levels below
   it. Today a build unit has nothing below it and no code is ever read. — **C**
   1. **How will the user start generating?**
      Three ways (OQ1). — **C**
      1. **From a build unit?**
         Its right-click menu has "Generate code", which becomes "Refresh code" once it has been
         generated. — **C**
      2. **For the whole system?**
         A "Refresh all" generates or refreshes every build unit that has an adapter and a code
         path. — **C**
      3. **When a build unit is added or its code path is set?**
         The product asks whether to generate its code now. If the user says yes, it's generated;
         if not, nothing happens. — **C**
   2. **How will the product know which adapter reads a build unit?**
      The user picks it when adding or editing the build unit (U2, OQ2). C# is the only choice for
      now. A build unit with no adapter can't be generated. — **B** (adding and editing a build
      unit exist; picking an adapter doesn't)
   3. **How will the adapter find the build unit's code?**
      From the build unit's code path, inside the system's code location. For C#, the code path
      must point to a project file (OQ2). — **B** (the code path exists today but nothing reads it)
      1. **What happens if the code path isn't set, isn't a project file, or the code isn't there?**
         Nothing is generated, and the user is told why. A build unit that was generated before
         keeps its last contents and is marked "code not found" (U6). — **C**
   4. **What happens if the build unit's code isn't C#?**
      It isn't read. It stays a box with nothing inside it. — **C**
   5. **What will the adapter read?**
      The build unit's public types and members, the namespaces, folders and files that hold them,
      and the calls and inheritance between them (3). Types: classes, abstract classes, structs,
      interfaces, records, enums, delegates, and types inside other types. Members: methods,
      properties, fields, constructors, events, indexers, operators, and enum values (OQ5).
      Internal, protected and private types and members aren't shown (OQ6). — **C**
   6. **How will a generated build unit be kept up to date?**
      Only when the user asks, by refreshing it (Q21, 1.1). A refresh makes the contents match the
      code exactly: new items are added, items no longer in the code are removed, and calls and
      inheritance are found again (Q46). Opening a system never reads code. — **C**
   7. **How will users know when a build unit was last generated?**
      Each build unit shows when its code was last generated, or "Never generated" before the
      first time (G8). Today only the system shows a last-refreshed time, and it's always "Never
      refreshed". — **C**
   8. **How will generated contents be kept?**
      As part of the system's actual state, in its system folder, so anyone who opens the folder
      sees them without having the code (Q22). Generating is unsaved work until File → Save, like
      every other change (OQ3). — **C**
   9. **Can users change generated code nodes by hand?**
      No. They come only from the code, so they can't be added, renamed or removed by hand in the
      actual state; changes to code are planned in plans, which come in a later request (Q41,
      OQ4). — **C**

2. **How will users see a build unit's code?**
   By drilling into the build unit's box (double-clicking it, or Open in its right-click menu),
   which shows its own level: its top namespaces or folders, depending on the grouping (2.1).
   Today a build unit can't be opened. — **C**
   1. **How will users choose between namespace and folder grouping?**
      With an item in the View menu. Namespace grouping is the default. Switching redraws every
      level below the build unit in the other grouping. The choice is saved with the system in its
      system folder, so everyone who opens it sees the same grouping (OQ7). — **C**
      1. **What does namespace grouping show?**
         Namespaces, the namespaces inside them, the types in each namespace, and the members of
         each type. Files aren't shown (OQ8). — **C**
      2. **What does folder grouping show?**
         Folders, the folders inside them, the files in each folder, the types in each file, and
         the members of each type. — **C**
      3. **How is a type split across several files shown in folder grouping?**
         Once, under the first of its files, with all its members (OQ8). — **C**
      4. **How is a type inside another type shown?**
         Inside the type that holds it, next to that type's members (OQ5). — **C**
      5. **What about languages where folders and logical groups are the same, like TypeScript?**
         Both groupings show the same thing (Q6). Not built in this request, but nothing here may
         rule it out. — **C**
   2. **How will users drill down?**
      By double-clicking (or picking Open on) any box with contents: a build unit, namespace,
      folder, file or type. Its level shows only its contents. The path above the map grows with
      each step, for example World › system › component › build unit › namespace › type, and
      clicking a step goes back to it. Members can't be drilled into. — **B** (drilling and the
      path exist today down to a component)
   3. **How will users expand?**
      On any box with contents, by picking Expand in its right-click menu, by clicking the +
      toggle on the box, or by pressing Ctrl+E (Cmd+E on macOS) with the box selected (OQ10). The
      box grows in place on the current level and shows its contents inside it, while everything
      around it stays visible. Several boxes can be expanded at once, and an expanded box's
      contents can be expanded too. Collapse (the same menu item, the − toggle or Ctrl+E) puts it
      back. Members can't be expanded. — **C**
      1. **How do links show when an expanded box's contents link to things outside it?**
         The line runs from the inner box to the box outside. — **C**
      2. **How do links show when a linked node is hidden inside a closed box?**
         The links roll up into one line between the nearest visible boxes, with a count of how
         many links it stands for (Q42, OQ11). — **C**
      3. **How do links show when the other end isn't on the current level?**
         The line goes to a box for that other end, placed at the edge of the level (OQ11). — **C**
   4. **How will users arrange a code level?**
      The same way as the other levels: dragging boxes, linked boxes laid out in layers, and
      View → Fit to View and Reset Layout. Positions aren't saved. — **B**
   5. **How will users tell kinds of types and members apart?**
      Each box shows its kind as a label («class», «abstract class», «struct», «interface»,
      «record», «enum», «delegate», «method», «property», …), and types and members have different
      shapes (OQ9). — **C**

3. **How will connections between code nodes get into the system?**
   The adapter finds them while generating: calls become "calls" links, and inheritance becomes
   "inherits" and "implements" links (OQ12). Holding a reference and using a type in a signature
   (Q42) come later. — **C**
   1. **How will the three patterns get into the system?**
      They come built in to the product: "calls" pairs "reference" → "target", "inherits" pairs
      "derived" → "base", and "implements" pairs "type" → "interface" (OQ23). They aren't kept in
      the system folder and can't be changed, like "package reference" and "calls out to". — **C**
   2. **How will code nodes get their points?**
      They come built in. Every type and member has "reference" and "target"; every type also has
      "derived", "base", "type" and "interface". They're automatic from the moment a node is
      generated and can't be removed. Namespaces, folders, files and build units don't have them.
      — **C**
      1. **What icons do the points have?**
         Three new built-in icons: a "call" icon for "reference" and "target", an "inherits" icon
         for "derived" and "base", and an "implements" icon for "type" and "interface" (OQ9,
         OQ26). — **C**
   3. **What counts as a call?**
      A member calling a method, creating an instance (calling a constructor), or using a property
      or field, of a type in this build unit, another owned build unit or an external package
      (Q42, OQ12). — **C**
      1. **What about calls made by members that aren't shown?**
         They're credited to the public members that reach them. If public A calls private B, and B
         calls public C, the map shows A calls C (OQ24). — **C**
   4. **What counts as inheritance?**
      "Inherits": a class's base class, and an interface's base interfaces. "Implements": the
      interfaces a class or struct implements (OQ23, OQ25). — **C**
   5. **Do the patterns block loops?**
      "Calls" doesn't: A → B → A is allowed, and a member that calls itself shows as a link to
      itself, though today no item can be linked to itself (OQ13). "Inherits" and "implements" do,
      since code can't inherit in a loop. — **C**
   6. **What if one node calls another many times?**
      There's at most one link per source point → target point pair from one item to another, as
      today. — **A**
   7. **How will users see these links?**
      As a line with an arrowhead from the source node to the target node, labeled with the
      pattern's name ("calls", "inherits", "implements"), like other links today. — **B**
   8. **Can users draw or remove these links by hand?**
      No. They come only from the code, like generated nodes (OQ14). — **C**

4. **How will connections to and from other owned build units be shown?**
   On the viewed build unit's levels, next to its own nodes. — **C**
   1. **Which build units count as other owned build units?**
      Every build unit of the open system other than the viewed one, in the same component or in
      another component. — **C**
   2. **How are they drawn?**
      In the darker owned color, so they read as owned but not the build unit being viewed. — **C**
   3. **What do they show?**
      Only their nodes that the viewed build unit links to or is linked from, inside boxes for the
      type, namespace or folder, and build unit that hold them. Expanding them shows only those
      nodes (OQ15). — **C**
   4. **Where does drilling into another owned build unit's node lead?**
      To that build unit's own levels, at that node, where it becomes the viewed build unit and is
      drawn in the owned color (OQ15). — **C**
   5. **Are links in both directions shown?**
      Yes. Links from the viewed build unit's nodes out to other build units, and links from other
      build units into it, both show. Links into it are only known once the other build unit has
      been generated. — **C**

5. **How will links to another build unit's code be made while generating?**
   When the adapter finds that the code uses another build unit of the open system, what happens
   depends on that build unit. — **C**
   1. **What if that build unit exists and has been generated?**
      The link is made to the node in it. — **C**
   2. **What if it has been generated but the node can't be found in it?**
      The link is still made, to a stand-in for the node (named from the code), and it shows a
      mismatch warning: this link doesn't match the code found in that build unit. The warning
      shows when that build unit was last generated, and has a Refresh button. — **C**
      1. **What does the warning's Refresh button do?**
         It refreshes the other build unit. Afterwards links to it are checked again, and a warning
         whose node is now found goes away. — **C**
   3. **What if it exists but hasn't been generated?**
      It's generated first, then generation of this build unit carries on. That build unit may in
      turn generate others it uses, and so on. — **C**
      1. **What if a build unit in that chain is already being generated?**
         It isn't generated a second time in the same run; links to it are made once it's done. —
         **C**
      2. **What if one in the chain can't be generated (code not found, no adapter, or not C#)?**
         Generation carries on. Links into that build unit show the mismatch warning, with its
         last-generated time or "Never generated" (OQ16). — **C**
   4. **What if that build unit doesn't exist yet?**
      If a build unit with the same code path exists anywhere in the system, that one is used.
      Otherwise the adapter adds one from what the code says, filling in its details (ID, name,
      code path, the C# adapter) on its own so the user isn't asked anything, then generates it
      (5.3, OQ17). — **C**
      1. **Which component does it go in?**
         The component of the build unit that uses it (OQ17). — **C**
      2. **What if the filled-in ID or name is already taken in that component?**
         A number is added to make it unique, for example `core-2` and "Core 2" (OQ17). — **C**
   5. **Is a "package reference" link made between the two build units?**
      Yes. When a build unit's project refers to another build unit's project, a "source reference
      → source code" link is made between them, in the same component or not. A refresh adds and
      removes the links generating made so they match the code; links the user made by hand are
      left alone (OQ18). — **B** (these links exist today, made by hand within one component)
   6. **How does the user find out what was added or generated along the way?**
      Each build unit added or generated along the way gets a new mark on its box. The marks go
      away when the system is closed: by closing the app or opening another system (OQ19). — **C**

6. **How will connections into external packages be shown?**
   As gray boxes on the map, holding only what the system's code touches. — **C**
   1. **How will external packages get into the system?**
      The adapter adds one while generating, the first time a build unit's code uses it, and adds
      what the code touches in it. Nothing in it is read beyond that. — **C**
   2. **What does an external package show?**
      Only the members and types the system's code calls, inherits from or implements, inside the
      type and namespace that hold them. — **C**
   3. **Can users drill into or expand an external package?**
      Yes, like an owned build unit, but it only ever holds the touched items. — **C**
   4. **Is one external package shared by every build unit that uses it?**
      Yes: one per package and version for the whole system. Two versions of the same package are
      two external packages (OQ20). — **C**
   5. **Where do external packages appear?**
      On the code levels where they're used, and next to the build units that use them on a
      component's level (OQ20). — **C**
   6. **What happens to an external package no longer used?**
      A refresh removes touched items no longer used, and removes the package when nothing uses it.
      — **C**
   7. **Do the platform's own libraries count as external packages?**
      Yes, but they're hidden by default, with their own View menu item to show them. Other
      external packages are shown by default (OQ21). — **C**

7. **How will calls to and from external systems be shown?**
   Not in this request. Only external packages show; connecting code to the external systems in
   the world view comes in a later request (OQ22). — **C**

8. **How will users tell the viewed build unit, other owned build units and outside code apart?**
   By color: very light blue for the viewed build unit and everything in it, a slightly darker
   light blue for other owned build units, and gray for external packages and external systems. The
   selected, target and not-allowed looks stay a border, as today. The colors are only how the app
   draws boxes; they aren't saved and the user can't set them. — **B** (light blue and gray exist
   today; the darker variant doesn't)

## Domain model

| Concept | Status | Meaning in this request |
|---|---|---|
| Build Unit | documented | Now has a language adapter the user picks, and contents generated from its code, with a last-generated time. Its code path must be a project file for C#. Can be added automatically while generating another build unit. Drilled into to see its code. Drawn light blue when viewed, darker light blue when shown from another build unit's map. |
| Language Adapter | new (in product notes, Q8, Q9) | The part of the product that reads one language's code into the levels below a build unit. The user picks one per build unit. The C# adapter is the first. |
| Namespace | new | A logical group of types the code declares; can hold other namespaces. Shown in namespace grouping. |
| Code Folder | new | A folder of the build unit's code on disk; can hold folders and files. Shown in folder grouping. Different from the System Folder. |
| Code File | new | One file of the build unit's code; holds types. Shown only in folder grouping. |
| Type | new | A public class, abstract class, struct, interface, record, enum or delegate, possibly inside another type. Holds members. Has the "reference", "target", "derived", "base", "type" and "interface" points. |
| Member | new | Something public inside a type: a method, property, field, constructor, event, indexer, operator or enum value. Has the "reference" and "target" points. Nothing below it. |
| External Package | new (in product notes as "external box", Q47) | Code the system uses but doesn't own, one per package and version. Holds only the types and members the system's code touches, with their types and namespaces. Gray. Platform libraries are hidden by default. |
| Integration | documented | Now also found from the code: "calls", "inherits" and "implements" links between types and members, across build units and components and into external packages, and "source reference" links between build units. Can carry a mismatch warning. A "calls" link can join a member to itself. |
| Integration Pattern | documented | Gains three built-in patterns: "calls" (doesn't block loops), "inherits" and "implements" (both block loops). |
| Source Integration Point | documented | Gains built-in points "reference" (types and members), "derived" and "type" (types). |
| Target Integration Point | documented | Gains built-in points "target" (types and members), "base" and "interface" (types). |
| Actual State | documented | Now also holds each build unit's generated contents, links and last-generated time, and external packages. |
| Component | documented | Can now gain build units added automatically by generation, not only by hand. |
| System | documented | Remembers its grouping (namespace or folder). Its "every box inside it is light blue" rule changes: other owned build units use a darker variant. |
| Code Location | documented | Unchanged; the adapter reads code from inside it. |
| System Folder | documented | Unchanged; holds the generated contents and grouping choice as part of the system. |
| External System | documented | Unchanged; connecting code to it comes later (OQ22). |
| Drill down, expand, owned colors, mismatch warning, new mark, path above the map | not concepts (display only) | How the app shows things. Never saved. |

**Watch out:** "folder" now means two things. A Code Folder is a folder of the user's code; the
System Folder is VizArchitect's own folder for a system. "External" also means two things: an
External System is a system in the world view; an External Package is outside code a build unit
uses. The request says "external build units" for other build units in the system; here those are
**other owned build units**, which are owned, not external. "Type" is both a concept and the name
of the "implements" pattern's source point.

### Behavior

**Generate a build unit's code (1, 5)**
- Relationships: a Build Unit's Language Adapter reads its code from inside the system's Code
  Location and fills in its Namespaces, Code Folders, Code Files, Types and Members, and the
  Integrations between them. The result is part of the Actual State, kept in the System Folder.
  Generating may add Build Units to a Component, and External Packages to the Actual State.
- Policies: **only** C# is read; a build unit in another language stays empty. **Only** public
  types and members are shown; calls through hidden members are credited to the public caller.
  Code is read **only** when the user asks. **If** the code isn't found, nothing is generated and
  earlier contents are kept and marked "code not found". Generated nodes and links **can't** be
  changed by hand. A refresh makes contents match the code exactly. A build unit is generated **at
  most once** per run. An existing build unit with the same code path is reused **instead of**
  adding one; a taken ID or name gets a number added.
- Events: **when** the user picks Generate/Refresh code or Refresh all, generating runs. **When** a
  build unit is added or its code path is set, the user is asked whether to generate it **now**.
  **When** generating finds that the code uses another build unit that **hasn't** been generated,
  that one is generated **first**; **if** it doesn't exist, it's added with filled-in details,
  **then** generated; **if** it can't be generated, generating carries on and links into it show a
  mismatch warning. **Once** generated, the build unit's last-generated time is set and it's
  unsaved work until File → Save. Build units added or generated along the way get a new mark
  **until** the system is closed.

**See a build unit's code (2)**
- Relationships: a Build Unit holds Namespaces or Code Folders, depending on the System's
  grouping; Namespaces hold Namespaces and Types; Code Folders hold Code Folders and Code Files;
  Code Files hold Types; Types hold Types and Members.
- Policies: **only** boxes with contents can be drilled into or expanded; Members **can't**. The
  grouping changes **only** how nodes are grouped, not what's in the build unit, and is saved with
  the System. A type split across files is shown **once**, under its first file.
- Events: **when** the user drills into a box, its level shows **only** its contents and the path
  above the map grows. **When** the user expands a box, its contents show inside it and the rest of
  the level stays. **When** linked nodes are hidden, their links roll up into one line with a
  count.

**Find connections (3, 4, 6)**
- Relationships: a "calls" Integration starts from the "reference" point on a calling Type or
  Member and ends at the "target" point on the called one. An "inherits" Integration goes from a
  Type's "derived" point to its base Type's "base" point; an "implements" Integration from a Type's
  "type" point to an interface's "interface" point. Either end can be in the viewed Build Unit,
  another owned Build Unit, or an External Package.
- Policies: the points are on **every** Type (and Member, for "reference" and "target") and
  **only** on them, and **can't** be removed. "Calls" **doesn't** block loops and may join a member
  to itself; "inherits" and "implements" block loops. From an External Package, **only** touched
  items and their type and namespace are kept; nothing else is read. Other owned build units show
  **only** their touched nodes. Platform libraries are hidden by default.
- Events: **when** a link's far end **can't** be found in an already generated build unit, the
  link shows a mismatch warning with that build unit's last-generated time. **When** the user
  presses its Refresh button, that build unit is refreshed and its links are checked again.
  **When** the user drills into another owned build unit's node, that build unit becomes the viewed
  one.

**Show ownership (8)**
- Relationships: the viewed Build Unit and its nodes are light blue; other owned Build Units are
  darker light blue; External Packages and External Systems are gray.
- Policies: the colors are **only** how the app draws boxes; they're **not** saved or set by the
  user.

## Domain changes

| Change | Concept | From | Doc updates |
|---|---|---|---|
| Adds | Language Adapter (`Adapters`): the part of the product, picked for each build unit, that reads one language's code into the namespaces or folders, files, types and members below the build unit, and finds the links between them; C# is the first. | 1, 1.2, 1.4 | `/mich-docs-init-domain-concept "Language Adapter" Adapters` |
| Adds | Namespace (`Map/Code`): a logical group of types that a build unit's code declares, which can hold other namespaces, shown when the map is grouped by namespace. | 2.1.1 | `/mich-docs-init-domain-concept "Namespace" Map/Code` |
| Adds | Code Folder (`Map/Code`): a folder of a build unit's code on disk, which can hold other folders and files, shown when the map is grouped by folder. | 2.1.2 | `/mich-docs-init-domain-concept "Code Folder" Map/Code` |
| Adds | Code File (`Map/Code`): one file of a build unit's code, holding the types written in it, shown when the map is grouped by folder. | 2.1.2 | `/mich-docs-init-domain-concept "Code File" Map/Code` |
| Adds | Type (`Map/Code`): a public class, abstract class, struct, interface, record, enum or delegate in a build unit's code or touched in an external package, which holds members and can call, be called, inherit and implement. | 1.5, 3.2 | `/mich-docs-init-domain-concept "Type" Map/Code` |
| Adds | Member (`Map/Code`): something public inside a type, such as a method, property, field, constructor, event, indexer, operator or enum value, which can call and be called and has nothing below it. | 1.5, 3.2 | `/mich-docs-init-domain-concept "Member" Map/Code` |
| Adds | External Package (`Map`): code a build unit uses that the open system doesn't own, one per package and version, shown in gray with only the types and members the system's code touches. | 6 | `/mich-docs-init-domain-concept "External Package" Map` |
| Redefines | Build Unit | 1, 2, 4, 5.4 | See below. |
| Redefines | Integration | 3, 4, 5, 6 | See below. |
| Redefines | Integration Pattern | 3.1, 3.5 | See below. |
| Redefines | Source Integration Point | 3.2 | See below. |
| Redefines | Target Integration Point | 3.2 | See below. |
| Redefines | Actual State | 1.6, 1.7, 1.8, 6.1 | See below. |
| Redefines | Component | 5.4 | See below. |
| Redefines | System | 2.1, 8 | See below. |

**Build Unit** (`map/build-unit.md`):
- **Concept doc**: the description's "giving it an ID, a name and, if they like, a description and
  a code path" adds "and a language adapter". "Later, an adapter will read the build unit's code
  into the levels below it (Folder / Group, Type, Member); for now a build unit has nothing below
  it." becomes "Its language adapter reads its code into the levels below it when the user
  generates or refreshes it: its namespaces or code folders (depending on the system's grouping),
  code files, public types and members, and the links between them. Only C# is read for now; a
  build unit in another language has nothing below it. The user drills into its box to see them."
  It adds "A build unit can also be added automatically, with filled-in details, when another
  build unit's code uses one that doesn't exist yet." **Rules** add: "The user picks a build unit's
  language adapter; one without an adapter can't be generated.", "A C# build unit's code path must
  point to a project file.", "A build unit's contents come only from its code; they can't be added,
  changed or removed by hand.", "A build unit's code is read only when the user generates or
  refreshes it: from its menu, with Refresh all, or after confirming when it's added or its code
  path is set. A refresh makes its contents match the code exactly.", "A build unit shows when its
  code was last generated, or "Never generated".", "If its code can't be found, nothing is
  generated, and contents from before are kept and marked "code not found".", "When generating
  finds that the code uses another build unit that hasn't been generated, that one is generated
  first. One that doesn't exist is reused by code path if it exists elsewhere in the system, or
  else added to the same component with its details filled in, a number added to a taken ID or
  name.", "Each build unit is generated at most once per run.", "A build unit added or generated
  along the way is marked new until the system is closed." and "The build unit being viewed is
  drawn light blue; another owned build unit shown on its map is drawn a darker light blue and
  shows only the nodes linked with the viewed one." **Watch out** adds: "The request calls other
  build units of the system "external build units"; they're owned, and aren't External Packages."
- **Related**: add "**has many** [Namespace](code/namespace.md)", "**has many**
  [Code Folder](code/code-folder.md)", "**has many** [Code File](code/code-file.md)", "**has
  many** [Type](code/type.md)", "**is read by** [Language Adapter](../adapters/language-adapter.md)
  — the one the user picked" and "**uses** [External Package](external-package.md)".
- **`README.md`**: "added by hand with an optional path to its code" becomes "added by hand (or
  automatically when other code uses it), with a path to its code that its language adapter reads
  into its namespaces or folders, files, types and members".
- **`ontology.ttl`**: update Build Unit's `rdfs:comment` to match the new description. The arrows
  to the new concepts are added with their inits.

**Integration** (`integration/integration.md`):
- **Concept doc**: the description adds "Links can also be found in the code, not made by hand:
  "calls", "inherits" and "implements" links between types and members, in the same build unit,
  another build unit of the system, or an external package, and "source reference" links between
  build units whose projects refer to each other." **Rules**: "Both ends are build units in the
  same component, or both are systems in the world view, and they're different items." becomes
  "Both ends are build units (in the same component, unless the link was found in the code), or
  both are systems in the world view, or both are types or members, in any build units of the
  system or in external packages. The two ends are different items, except that a "calls" link may
  join a member to itself." Add: "Links found in the code come only from the code, can't be made or
  removed by hand, and a refresh finds them again; hand-made links are left alone." and "A link
  found in the code whose far end can't be found in an already generated build unit is kept and
  shows a mismatch warning, with that build unit's last-generated time and a Refresh button."
- **Related**: add "**starts at** [Type](../map/code/type.md)", "**ends at**
  [Type](../map/code/type.md)", "**starts at** [Member](../map/code/member.md)" and "**ends at**
  [Member](../map/code/member.md)".
- **`README.md`**: "a link a user makes by hand" becomes "a link a user makes by hand, or that's
  found in the code,"; add '; "calls", "inherits" and "implements" links join types and members'.
- **`ontology.ttl`**: update its `rdfs:comment` to match. The arrows to Type and Member are added
  with their inits.

**Integration Pattern** (`integration/integration-pattern.md`):
- **Concept doc**: "Two patterns come built in" becomes "Five patterns come built in", adding
  ""calls", which pairs "reference" → "target" between types and members; "inherits", which pairs
  "derived" → "base" between types; and "implements", which pairs "type" → "interface" between
  types". **Rules** add: ""Calls" doesn't block loops, so code may call back into code that calls
  it. "Inherits" and "implements" block loops."
- **Related**: no change.
- **`README.md`**: '"package reference" and "calls out to" come built in' becomes '"package
  reference", "calls out to", "calls", "inherits" and "implements" come built in'.
- **`ontology.ttl`**: update its `rdfs:comment` to match.

**Source Integration Point** (`integration/source-integration-point.md`):
- **Concept doc**: the description adds ""reference", with the call icon, on every type and member
  automatically, and "derived", with the inherits icon, and "type", with the implements icon, on
  every type automatically". **Rules** add: ""reference" is for types and members only; "derived"
  and "type" are for types only.", ""reference" doesn't block loops; "derived" and "type" do."
- **Related**: add "**is on** [Type](../map/code/type.md) — reference, derived and type,
  automatically" and "**is on** [Member](../map/code/member.md) — reference, automatically".
- **`README.md`**: add '; "reference" is on every type and member, "derived" and "type" on every
  type'.
- **`ontology.ttl`**: update its `rdfs:comment` to mention types and members. The arrows are added
  with the Type and Member inits.

**Target Integration Point** (`integration/target-integration-point.md`):
- **Concept doc**: the description adds ""target", with the call icon, on every type and member
  automatically, and "base", with the inherits icon, and "interface", with the implements icon, on
  every type automatically". **Rules** add: ""target" is for types and members only; "base" and
  "interface" are for types only."
- **Related**: add "**is on** [Type](../map/code/type.md) — target, base and interface,
  automatically" and "**is on** [Member](../map/code/member.md) — target, automatically".
- **`README.md`**: add '; "target" is on every type and member, "base" and "interface" on every
  type'.
- **`ontology.ttl`**: update its `rdfs:comment` to mention types and members. The arrows are added
  with the Type and Member inits.

**Actual State** (`map/actual-state.md`):
- **Concept doc**: the description's "Today it's made up of …" adds "each build unit's generated
  contents (namespaces, code folders, code files, types and members) and the links found between
  them, the external packages they use, and when each build unit was last generated". **Rules**:
  "The actual state is refreshed from the code only when the user asks" adds "for one build unit or
  all of them". Add: "Generated contents come only from the code and can't be changed by hand in
  the actual state.", "Generating is unsaved work until the next File → Save." and "External
  packages are part of the actual state."
- **Related**: add "**has many** [External Package](external-package.md)".
- **`README.md`**: no change.
- **`ontology.ttl`**: update its `rdfs:comment` to match. The arrow to External Package is added
  with its init.

**Component** (`map/component.md`):
- **Concept doc**: the description's "A component holds build units" adds ", which the user adds
  by hand or generation adds when code uses a build unit that doesn't exist yet". **Rules** add: "A
  build unit added by generation goes in the component of the build unit whose code uses it; a
  number is added to its ID or name if taken."
- **Related**: "**has many** Build Unit — added by hand on the component's level of the map" adds
  "or by generation".
- **`README.md`**: no change.
- **`ontology.ttl`**: no change.

**System** (`map/system.md`):
- **Concept doc**: **Rules** add: "A system remembers whether its build units' code is grouped by
  namespace (the default) or by folder; the choice is saved with it." "The open system's box, and
  every box inside it at every level, is drawn light blue" adds "; another owned build unit shown
  on a build unit's map is drawn a darker light blue".
- **Related**: no change.
- **`README.md`**: no change.
- **`ontology.ttl`**: no change.

## Non-functional requirements

None are stated outright. These follow clearly from the request and from product decisions already
in context:

- **Fits other languages later:** the levels, words, groupings and patterns must work for languages
  other than C#, such as TypeScript, where folders and logical groups are the same (the request;
  Q6, Q11). Nothing about C# may leak into how the map works for every language.
- **No flood of questions:** generating, including adding and generating other build units along
  the way, runs without asking the user anything. The only question is the one confirmation before
  generating a newly added build unit or new code path.
- **Opening stays fast:** opening a system never reads code; code is read only when the user asks
  (Q21).
- **Age is always visible:** each build unit's last-generated time is always visible, and the
  mismatch warning shows the other build unit's (G8).
- **Reviewable without the code:** generated contents in the system folder are enough to see the
  map on a machine without the code (Q22).
- **Shareable folder:** generated contents and the grouping choice saved in the system folder must
  work on any team member's machine, with nothing specific to one machine in them.
- **Easy to tell apart:** light blue, darker light blue and gray must be clearly different at a
  glance, and the selected, target and not-allowed borders must stay clear on all three. The three
  new point icons must be clearly different from each other and from the existing ones.
- **Readable at size:** a build unit can hold many types and members; drilling down, expanding,
  rolling up links and hiding platform libraries must keep each level readable (the product's core
  idea; U7).
- **Speed to be measured:** no speed target is set for reading code yet; measure the first version,
  then decide (G2).
- **Runs everywhere:** works the same on Windows, macOS and Linux (D3.3).

## Open questions

- **OQ1** (breakdown 1.1): How does the user start generating? From each build unit's right-click
  menu only, or also a "Refresh all" for the whole system (the product notes' refresh, Q21)? Does
  generating also happen right after a build unit is added or its code path is set?
  **Answer:** All three: the build unit's menu, Refresh all, and automatically when a build unit is
  added or its code path is set, but with a prompt to confirm before the automatic one.
- **OQ2** (breakdown 1.2, 1.3): Does the user pick the C# adapter for each build unit (U2), or does
  the product work it out from the code path? What must a C# build unit's code path point to: a
  project file, or a folder holding one?
  **Answer:** The user picks the adapter. The code path must be a project file.
- **OQ3** (breakdown 1.8): Is generating unsaved work until File → Save, like every other change
  today, or is it saved straight away?
  **Answer:** Unsaved until File → Save.
- **OQ4** (breakdown 1.9): Confirm that generated code nodes can't be added, renamed or removed by
  hand in the actual state.
  **Answer:** Confirmed: read-only.
- **OQ5** (breakdown 1.5; "but not limited to"): Which other kinds of type and member are shown?
  For example records, enums, delegates, events, indexers, operators and nested types.
  **Answer:** All of them: records and enums (enum values as members), delegates, events, indexers,
  operators, and nested types.
- **OQ6** (breakdown 1.5): Are only public types and members shown, or also internal, protected and
  private ones? The request says "public members", but hiding private ones also hides the calls
  that go through them.
  **Answer:** Public only. (OQ24 covers the calls through hidden members.)
- **OQ7** (breakdown 2.1): Where is the folder / namespace toggle, which grouping is the default,
  and is the choice remembered (per user, per system, or not at all)?
  **Answer:** In the View menu. Namespace by default. Remembered in the system folder.
- **OQ8** (breakdown 2.1.1, 2.1.3): Do files show in namespace grouping? How is a type split across
  several files (a partial type) shown in folder grouping, and how is a type inside another type
  shown?
  **Answer:** No files in namespace grouping. A partial type shows once, under its first file, with
  all its members. (Nested types are covered by OQ5: inside the type that holds them.)
- **OQ9** (breakdown 2.5, 3.2.1): What do the kinds of type and member look like (a label, an icon,
  a shape), and what icons do "reference" and "target" have?
  **Answer:** A kind label plus a distinct shape for types and for members. "Reference" and
  "target" get a new "call" icon.
- **OQ10** (breakdown 2.3): How does the user expand and collapse a box: a right-click menu item, a
  toggle on the box, a key, or more than one?
  **Answer:** All three: the right-click menu, a +/− toggle on the box, and Ctrl+E on the selected
  box.
- **OQ11** (breakdown 2.3.2, 2.3.3): When calls are hidden inside closed boxes, do they roll up
  into one line between the visible boxes, with a count (Q42)? How is a call to or from something
  not on the current level shown?
  **Answer:** They roll up into one line with a count. A call to something off the level goes to a
  box for it at the edge of the level.
- **OQ12** (breakdown 3, 3.3): What counts as a call: method calls and creating an instance (Q42),
  and also using a property or field? Are the other relationships in the product notes (inheriting
  or implementing, holding a reference, using a type in a signature) found in this request, and if
  so, under which pattern? The request says "relationships and calls".
  **Answer:** Calls (calling a method, creating an instance, using a property or field) plus
  inheritance, as its own built-in pattern. The rest come later. (OQ23 makes inheritance two
  patterns.)
- **OQ13** (breakdown 3.5): Does "recursive" mean loops between nodes (A → B → A), a member calling
  itself, or both? Today an item can't be linked to itself.
  **Answer:** Both.
- **OQ14** (breakdown 3.8): Can users draw or remove "calls" links by hand, or do they only come
  from the code?
  **Answer:** Only from the code.
- **OQ15** (breakdown 4.3, 4.4): When another owned build unit shows on the viewed build unit's
  map, does expanding it show only the nodes this build unit touches, or all its contents? Does
  drilling into it stay on this map or go to that build unit's own levels?
  **Answer:** Only the touched nodes. Drilling in goes to that build unit's own levels, where it
  becomes the viewed one.
- **OQ16** (breakdown 5.3.2): If a build unit in the chain can't be generated (code not found, or
  not C#), does generation of this build unit carry on, with links to it shown with a warning, or
  stop?
  **Answer:** Carry on; links into it show the mismatch warning.
- **OQ17** (breakdown 5.4.1, 5.4.2): Which component does an automatically added build unit go in:
  the same component as the build unit calling into it, or somewhere else (the notes' "module",
  U5)? What happens if the filled-in ID or name is already taken in that component?
  **Answer:** The same component. If a build unit with the same code path already exists anywhere
  in the system, it's reused instead of adding one; otherwise a taken ID or name gets a number
  added.
- **OQ18** (breakdown 5.5): When generating finds that a build unit uses another (a project
  reference), is a "package reference" link made between them automatically?
  **Answer:** Yes, a "source reference → source code" link, kept in sync on refresh.
- **OQ19** (breakdown 5.6): How does the user find out which build units were added or generated
  along the way: a summary after generating, a mark on the boxes, or nothing?
  **Answer:** A mark on the boxes, which goes away when the system is closed (closing the app or
  opening another system).
- **OQ20** (breakdown 6.4, 6.5): Is one external package shared by every build unit that uses it,
  and are different versions of the same package told apart? Where does it appear on the map above
  the build unit's level?
  **Answer:** Shared across the system, with versions told apart. Shown on the code levels where
  it's used, and next to the build units that use it on a component's level.
- **OQ21** (breakdown 6.7): Do the platform's own libraries count as external packages? Are
  external packages hidden by default, with a button to show them, as the product notes say (U7)?
  **Answer:** Platform libraries are external packages, hidden by default with their own toggle.
  Other external packages are shown by default.
- **OQ22** (breakdown 7): How does C# code show a call to or from an external system in the world
  view? For example, does the user link an external package to an external system, or is it only
  the external package that shows? What does "calls from external systems" mean in code?
  **Answer:** Only external packages for now. Connecting code to external systems comes in a later
  request.
- **OQ23** (breakdown 3.1, 3.4; from OQ12): What are the inheritance pattern and its points called,
  and does it block loops?
  **Answer:** Two patterns: "inherits" (derived → base) and "implements" (type → interface). Both
  are on types only and block loops.
- **OQ24** (breakdown 3.3.1; from OQ6): With public only, what happens to calls that pass through
  hidden members? For example, public A() calls private B(), which calls public C().
  **Answer:** They're credited to the public caller: the map shows A → C.
- **OQ25** (breakdown 3.4; from OQ23): Is an interface extending another interface "inherits" or
  "implements"?
  **Answer:** "Inherits". "Implements" is only a class or struct implementing an interface.
- **OQ26** (breakdown 3.2.1; from OQ23): What icons do the inheritance points use?
  **Answer:** Two new icons: one for the "inherits" points, another for the "implements" points.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

**Fixed while checking (OQ1 to OQ26, 2026-11-27):**
- Added OQ23 to OQ26 while asking, from the answers to OQ6 and OQ12, and recorded their answers.
- Added the "inherits" and "implements" patterns and their four points to **Built-in setup**, the
  breakdown (3), the domain model and the Integration Pattern, Source and Target Integration Point
  changes.
- Split breakdown 1.1 into its three ways to start generating, and 2.3.2 into rolled-up links and
  links to things off the level.
- Breakdown 3.6 is now **A** (at most one link per pair is today's rule, unchanged), and 5.5 is
  **B** ("source reference" links exist today, made by hand).
- Added to Integration that links can be found in the code, can join build units in different
  components, and that a "calls" link can join a member to itself.
- Added the grouping choice to System's domain change, since it's saved with the system (C3).
- External System is no longer marked as possibly changing, since OQ22 leaves it for later (C3).
- No open questions remain.
