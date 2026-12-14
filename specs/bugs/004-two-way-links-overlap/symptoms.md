- **Bug**: 004
- **Created**: 2026-12-14
- **Source**: reported directly (first noticed during the hand check for `specs/006-world-view-external-systems`, task notes)

# Summary

On the map, when two boxes are linked in both directions (A links to B, and B links to A), the two links are drawn on top of each other. The user sees what looks like one line with an arrowhead at each end, and can't tell the two links apart or pick out either one. Seen in the world view (the system and the outside systems it works with); the user thinks they have seen it in another view too.

# Reproduction Steps

1. Open a system in the desktop app and go to the world view.
2. Add a link from the system to an outside system (for example, the system calls a payment service).
3. Add a second link going the other way, from that outside system back to the system (for example, the payment service calls back with a webhook).
4. Look at the line between the two boxes, then try to click each link to select it.
5. [NEEDS CLARIFICATION: which other view also shows this. The user has seen it somewhere else on the map but can't remember where.]

# Expected Behavior

Two separate lines between the two boxes, one for each direction, each with its own arrowhead and label. Each one can be clicked and selected on its own.

# Actual Behavior

Both links are drawn along the same path. They look like a single line with an arrowhead at both ends. The two links can't be told apart on screen. [NEEDS CLARIFICATION: whether clicking can ever reach the link underneath (for example, near one end), or only ever the one on top. The user hasn't tried this yet.]

No error message is shown.

# Reporter Notes

- From the 006 hand check: "No task covers offsetting them; left for a follow-up." (unverified suggestion that the fix is to shift the two lines apart)
- The user thinks the same thing happens elsewhere on the map, but doesn't remember which view. (unverified)

# Symptoms Checklist

- [x] Describes only what was observed — no root cause, code paths, or fix
- [x] Uses business and domain language — no classes, files, tables, endpoints, services, or other technical terms outside Reporter Notes
- [x] Reproduction steps are concrete and numbered, or unknowns are marked `[NEEDS CLARIFICATION: …]`
- [x] Expected and actual behavior are both stated, and clearly differ
- [x] Actual behavior quotes any error messages exactly as reported
