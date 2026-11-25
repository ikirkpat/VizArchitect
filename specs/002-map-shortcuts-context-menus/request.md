# Request: Map shortcuts and right-click menus

**Source:** reported directly

> Add the following shortcuts:
>
> - Make it so I can pan around the canvas by clicking, holding and dragging
> - Make it so I can zoom in and out
> - Allow shortcuts for operations:
>   - CTRL+s => save
>   - CTRL+o => open
> - When I right click on empty space the canvas, I should be presented with a context menu for the
>   currently viewing node with the following actions:
>   - When in the system level view, a button to add a component
> - When I right click on a component, I should be presented with a context menu with the following
>   actions for that component:
>   - A button to edit the component
>   - A button to delete the component (with confirmation modal)
>   - A button to rename the component
> - When I left click on a component, that component should be selected (I believe this is already
>   built). Then, when I press "delete", the delete acton for that component is fired (prompting
>   with a confirmation modal of course)
>
> This pattern of UX features will be a pattern throughout the app.

**Absolute terms:**

- "a pattern **throughout** the app": means every map level, later. Each later level of the map
  and its items gets the same pattern (right-click menus, select then Delete, pan, zoom) when that
  level is built. This request only builds it for the System level and its components.

**Scope:** moving around the map (pan and zoom), moving component boxes by dragging them, keyboard
shortcuts for File → New system, File → Open system and File → Save, a right-click menu on empty
map space at the System level, a right-click menu on a component, and removing the selected
component with the Delete or Backspace key. The map's Add component, Edit component and Remove
component buttons go away.

**Words used here:**

- **Map view**: the part of the map on screen right now: how far it's zoomed in and which part it
  shows. Panning and zooming change only the map view, never the system.
- **Right-click menu**: the request's "context menu". A short list of actions that opens where the
  user right-clicks.
- **Remove**: the request says "delete"; the product's word is "remove", and it stays "remove"
  everywhere (OQ9). The Delete key is still the Delete key.
- **Shortcut keys**: "Ctrl" below means Ctrl on Windows and Linux, and Cmd on macOS (OQ3).

**Marks:** A = already in the product. B = in the product, needs to change. C = not in the product
yet.

## Breakdown

1. **How will the architect move around the map?**
   By clicking, holding and dragging on empty space on the map; the map view follows the pointer
   (G3: "click and drag to pan"). — **C**
   1. **How does the architect move around the map today?**
      With scroll bars, which appear when the boxes don't fit in the window. These go away; panning
      and zooming replace them (OQ2). — **B**
   2. **What happens when the drag starts on a component's box instead of empty space?**
      It moves that box, not the map (OQ1). See 2. — **C**
   3. **Does a click without a drag still select or clear the selection?**
      Yes. A click on a box still selects it, and a click on empty space still clears the
      selection, as today. Only a click on empty space that moves becomes a pan. — **A**
   4. **Does panning count as unsaved work?**
      No. It changes only the map view, not the system, so it's never unsaved work and never saved
      (G3). — **C**

2. **How will the architect move a component's box?**
   By clicking, holding and dragging the box; it follows the pointer and stays where it's dropped
   (OQ1). The product notes already allow this (D5.8). — **C**
   1. **Does the dragged box get selected?**
      Yes. Pressing on a box selects it, as today. — **A**
   2. **Is the box's new spot saved?**
      No. Box positions aren't saved to the system folder (D5.8), so moving a box is never unsaved
      work. — **C**
   3. **How long does the box stay where the architect put it?**
      While the system stays open, through any change to the map, such as adding, renaming or
      removing a component. When the system is opened again, every box goes back to the automatic
      layout (OQ13). — **C**
   4. **Do the other boxes move when the map changes?**
      No. Once the map is shown, no box moves on its own while the system stays open (OQ13). New
      boxes go where the architect right-clicked (5.1.2). Today every change re-runs the automatic
      layout for every box. — **B**

3. **How will the architect zoom in and out?**
   By scrolling the mouse wheel over the map (G3: "scroll to zoom"). Zooming changes only the size
   of the view. It never changes what's shown and never switches to another map level (G3).
   — **C**
   1. **What does zooming center on?**
      The mouse pointer: the spot under the pointer stays under it (OQ2). — **C**
   2. **How far can the architect zoom in or out?**
      Up to a sensible closest and farthest limit (OQ2). — **C**
   3. **Is there a keyboard way to zoom, or a way to get back to the starting view?**
      No, not in this request (OQ2). — **C** (nothing to build)
   4. **Does zooming count as unsaved work?**
      No, for the same reason as panning (1.4). — **C**
   5. **What happens to the map view when the map changes, or another system opens?**
      Adding, renaming, moving or removing a component leaves the view where it is. Opening another
      system, or starting a new one, goes back to the starting view (OQ12). — **C**

4. **How will the architect save with the keyboard?**
   Ctrl+S does exactly what File → Save does. — **C**
   1. **How does File → Save work today?**
      It writes all unsaved work to the system folder; the first save of a new system asks where
      the folder goes; it's greyed out when there's nothing to save. — **A**
   2. **What happens if the architect presses Ctrl+S with nothing to save, or no system open?**
      Nothing, the same as File → Save being greyed out. — **C**
   3. **What happens if the save fails or the architect backs out of picking a folder?**
      The same as File → Save: they're told what went wrong (for a failure) and the unsaved work
      stays. — **A**
   4. **How will the architect find out the shortcut exists?**
      The File menu shows it next to Save (OQ3). — **B**

5. **How will the architect open a system with the keyboard?**
   Ctrl+O does exactly what File → Open system does, and the File menu shows it (OQ3). — **C**
   1. **How does File → Open system work today?**
      The architect picks a system folder. With unsaved work, they're first asked to save, discard
      or cancel. — **A**

6. **How will the architect start a new system with the keyboard?**
   Ctrl+N does exactly what File → New system does, and the File menu shows it (OQ3, OQ4). — **C**
   1. **How does File → New system work today?**
      With unsaved work, the architect is first asked to save, discard or cancel; then they enter
      the new system's ID, name and optional description. — **A**

7. **How will the architect act on the map level they're looking at?**
   By right-clicking empty space on the map, which opens a right-click menu for the level being
   shown. — **C**
   1. **What's in the menu at the System level?**
      Only **Add component** (OQ5). — **C**
      1. **How does adding a component work?**
         It opens the "Add component" dialog for the ID, name and optional description, which
         refuses a taken ID or name, or an ID that isn't allowed. This is the dialog the Add
         component button opens today; the button goes away (OQ11). — **B**
      2. **Where does the new component appear on the map?**
         Where the architect right-clicked (OQ6). Today the automatic layout places it. Like a
         dragged box, it stays there while the system is open, and isn't saved (2.2, 2.3).
         — **B**
   2. **What happens to the selected component when the architect right-clicks empty space?**
      The selection clears, the same as a left click on empty space (OQ8). — **C**
   3. **What happens if the architect right-clicks with no system open?**
      No menu. There's no map to act on. — **C**

8. **How will the architect act on one component from the map?**
   By right-clicking its box, which selects it and opens a right-click menu for it (OQ8). The menu
   has **Edit**, **Rename** and **Remove**. These replace the Edit component and Remove component
   buttons, which go away (OQ11). — **C**
   1. **How will the architect edit the component?**
      **Edit** opens the "Edit component" dialog for that component (ID, name and description),
      the dialog the Edit component button opens today. — **B** (reached from the menu instead of
      a button)
   2. **How will the architect rename the component?**
      **Rename** opens a small dialog with just the component's ID and name, so the architect can
      change either or both (OQ7). The same rules apply as everywhere else: the ID must be in the
      allowed format and not taken, and the name can't be blank or match another component's,
      ignoring capital letters. Anything that breaks a rule is refused and the architect is told
      why. The change is unsaved work until the next save. — **C**
   3. **How will the architect remove the component?**
      **Remove** asks first, naming the component and warning that anything it owns goes with it.
      Cancel keeps it. This is the question the Remove component button asks today. — **B**
      (reached from the menu instead of a button)

9. **How will the architect remove a component with the keyboard?**
   They select the component (by clicking it), then press Delete or Backspace (OQ10). That asks
   first, the same as 8.3. — **C**
   1. **How does selecting a component work today?**
      Clicking a box selects it and outlines it; clicking empty space clears the selection.
      — **A**
   2. **What happens if the architect presses Delete or Backspace with nothing selected?**
      Nothing. — **C**
   3. **Can the key remove a component by accident while the architect is typing in a dialog?**
      No. The keys only act on the selected component while the map is in use, not while a dialog
      is open. — **C**

10. **How will the architect still edit the system's details and code location?**
    With the Edit system and Code location buttons, which stay. They aren't in the right-click menu
    (OQ5, OQ11). — **A**

11. **How will this pattern reach the rest of the app?**
    Every later map level, and its items, gets the same pattern (right-click menu on empty space
    for the level, right-click menu on an item, select then Delete or Backspace, drag to move, pan
    and zoom) when that level is built. Nothing beyond the System level is built in this request.
    — **C** (later requests)

## Domain model

| Concept | Status | Meaning in this request |
|---|---|---|
| System | documented | The open system. Its System level is the map shown; New system, Open system and Save act on it. |
| Component | documented | A box on the System level. The thing selected, dragged, right-clicked, edited, renamed and removed. |
| System Folder | documented | Where Ctrl+S writes the system, and what Ctrl+O opens. |
| Map level | not a concept (working term) | The level of the map being shown. Only the System level exists today. Also called "zoom level" in the product notes (Q10), but zooming here never changes the level (G3). |
| Map view | not a concept (working state) | How far the map is zoomed and which part is on screen. Never saved. |
| Box position | not a concept (working state) | Where a component's box sits on the map. Set by the automatic layout, by dragging, or by where the architect right-clicked to add it. Kept while the system is open; never saved (D5.8). |
| Selected component | not a concept (working state) | The one component picked on the map, if any. Never saved. |
| Unsaved work | not a concept (working state, as in request 001) | What Ctrl+S writes; what Ctrl+O and Ctrl+N ask about first. |

**Watch out:** "zoom level" in the product notes means a level of the map (System, Component, and
so on). Here, zooming only makes the view bigger or smaller; it never changes the level. The
request's "delete" is the product's "remove". Rename and Edit both change a component's ID and
name; Edit also changes its description.

### Behavior

**Pan the map (1)**
- Relationships: the architect moves the map view over the System level.
- Policies: a drag pans **only if** it starts on empty space. A click that doesn't move **only**
  selects or clears the selection. Panning **never** changes the system.
- Events: when the architect presses, holds and drags on empty space, the map view follows the
  pointer.

**Move a box (2)**
- Relationships: the architect moves one Component's box on the System level.
- Policies: box positions are **never** saved, so moving a box is **never** unsaved work. No box
  moves on its own while the system stays open.
- Events: when the architect presses on a box, it's selected; when they drag, it follows the
  pointer; when they let go, it stays. When the system is opened again, all boxes go back to the
  automatic layout.

**Zoom the map (3)**
- Relationships: the architect changes the size of the map view.
- Policies: zooming **never** changes what's shown or the map level (G3) and **never** changes the
  system. It stops at a closest and a farthest limit.
- Events: when the architect scrolls over the map, the view zooms in or out around the pointer.
  When another system opens or a new one starts, the view goes back to the start; when the map
  changes, it stays.

**New, open and save with the keyboard (4, 5, 6)**
- Relationships: Ctrl+N starts a new System; Ctrl+O opens a System Folder; Ctrl+S saves the open
  System to its System Folder.
- Policies: each shortcut does exactly what its File menu item does, under the same rules: Save
  does nothing **if** there's no unsaved work or no system open; New and Open ask about unsaved
  work first. The keys use Cmd **on** macOS and Ctrl elsewhere. The File menu shows each shortcut.
- Events: when the architect presses the shortcut, the same thing happens as choosing the menu
  item.

**Right-click on empty map space (7)**
- Relationships: the menu belongs to the map level shown; at the System level it adds a Component
  to the System.
- Policies: **only** actions for the level shown appear. At the System level that's **only** Add
  component. Adding follows the existing Component rules (ID and name required and unique, ID
  format).
- Events: when the architect right-clicks empty space, the selection clears and the menu opens
  where they clicked; when they pick Add component, the Add component dialog opens; when the
  component is added, its box appears where they right-clicked.

**Right-click on a component (8)**
- Relationships: the menu acts on the Component that was right-clicked.
- Policies: Edit and Rename follow the existing ID and name rules. Remove **always** asks first;
  Cancel keeps the Component. Every change is unsaved work until the next save.
- Events: when the architect right-clicks a box, it's selected and the menu opens; when they pick
  an action, it acts on that Component.

**Remove the selected component with the keyboard (9)**
- Relationships: Delete and Backspace act on the selected Component.
- Policies: the keys do something **only if** a Component is selected and no dialog is open. They
  **always** ask first.
- Events: when the architect presses Delete or Backspace, the remove question appears; when they
  confirm, the Component is removed and the change is unsaved work.

## Domain changes

None. The request changes how the architect reaches actions on the map, not what a system or
component is or how they relate. Editing, renaming and removing a component follow the documented
Component rules, which already allow changing the ID and name and already say a dragged box's
position isn't saved. Map view, box positions and selection are working states of the app, not
things the business keeps.

## Non-functional requirements

None are stated outright. These follow clearly from the request and from product decisions already
in context:

- **Smooth to pan, zoom and drag:** panning, zooming and dragging boxes should feel smooth,
  including on large maps. The product's canvas choice was made on zooming at 60 frames per second
  on normal maps, and about 49 with 2,000 boxes on screen (design notes).
- **Runs everywhere:** pan, zoom, dragging, right-click menus and keyboard shortcuts work on
  Windows, macOS and Linux (D3.3), with Cmd in place of Ctrl on macOS.
- **Removing is never silent:** every way to remove a component (menu, Delete, Backspace) asks
  first. Stated in the request.
- **Same pattern everywhere on the map:** later map levels must work the same way, so the architect
  learns it once (the "throughout" answer).

## Open questions

- **OQ1** (breakdown 1.2, 2): When the architect drags starting on a component's box, does that pan
  the map, or is dragging a box kept for moving boxes later (D5.8)?
  **Answer:** Dragging a box moves the box now, in this request. Positions aren't saved, per the
  product notes. Dragging on empty space pans.
- **OQ2** (breakdown 1.1, 3.1–3.3): Scrolling now zooms (G3). Do the scroll bars go away? Is there
  a closest and a farthest zoom? Does zooming center on the mouse pointer? Should there be
  keyboard zoom or a way back to the starting view?
  **Answer:** Keep it simple. Scroll bars go away. Zoom centers on the mouse pointer, with a
  sensible closest and farthest limit. No keyboard zoom or reset view for now.
- **OQ3** (breakdown 4.4, 5, 6): On macOS, are the shortcuts Cmd+S and Cmd+O instead of Ctrl?
  Should the File menu show each shortcut next to its item?
  **Answer:** Ctrl on Windows and Linux, Cmd on macOS. The File menu shows each shortcut next to
  its item.
- **OQ4** (breakdown 6): Should File → New system get a shortcut too (for example Ctrl+N)? Not
  asked for.
  **Answer:** Yes, add Ctrl+N (Cmd+N on macOS), doing the same as File → New system and shown in
  the menu.
- **OQ5** (breakdown 7.1, 10): Should the System-level right-click menu also offer Edit system and
  Code location? Not asked for.
  **Answer:** No. Only Add component.
- **OQ6** (breakdown 7.1.2): Should a component added from the right-click menu appear where the
  architect right-clicked, or where the automatic layout puts it (as today)?
  **Answer:** Where the architect right-clicked.
- **OQ7** (breakdown 8.2): How does Rename differ from Edit? Does Rename ever change the ID?
  **Answer:** A small dialog that also includes the ID, so the architect can change the ID and the
  name.
- **OQ8** (breakdown 7.2, 8): Does right-clicking a component also select it? Does right-clicking
  empty space clear the selection?
  **Answer:** Yes to both.
- **OQ9** (breakdown 8.3): Should the menu item say "Delete" (the request's word) or "Remove" (the
  product's word today)? Should the toolbar button and the question match it?
  **Answer:** "Remove" everywhere.
- **OQ10** (breakdown 9): Should Backspace also remove the selected component, since many macOS
  keyboards label it "delete"?
  **Answer:** Yes, Backspace too, on every OS.
- **OQ11** (breakdown 7.1.1, 8, 10): Do the Add component, Edit component and Remove component
  toolbar buttons stay now that the right-click menus do the same?
  **Answer:** Remove those three buttons. The Edit system and Code location buttons stay.
- **OQ12** (breakdown 3.5): When the map changes, does the map view stay where it was? When another
  system opens or a new one starts, does the view go back to the start?
  **Answer:** It stays when the map changes, and goes back to the start when another system opens
  or a new one starts.
- **OQ13** (breakdown 2.3, 2.4; arose from OQ1 and OQ6): Today any change to the map re-runs the
  automatic layout for every box. Once boxes can be dragged and placed, what happens to them when
  the map changes?
  **Answer:** Placed boxes stay put while the system stays open. They go back to the automatic
  layout when the system is opened again.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

**Fixed while checking:** OQ1 and OQ6 meant boxes can now be moved and placed, which raised what
happens to them when the map changes; added breakdown 2 and OQ13. OQ4 added breakdown 6 (Ctrl+N).
OQ11 removed the component buttons, so added breakdown 10 to confirm the system's own buttons stay.
Added "Box position" to the **Domain model**.
