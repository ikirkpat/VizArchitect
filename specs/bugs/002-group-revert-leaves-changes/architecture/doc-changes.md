# Architecture doc changes

No new service, module or test suite. One edit to an existing doc.

## `docs/architecture/modules/VizArchitect.Core.md`

**Planning** paragraph: replace "A membership entry is one package name's group (null for none), is
listed under its group, and makes the group modified." with:

"A membership entry is one package name's group (null for none). It belongs to the group the package
is in now and to the group it left (`PlannedSystem.GroupLeftBy`, which follows the plan's new group
IDs): both are modified, reverting either takes it back, and the change list shows it under the
group it's in, or under the group it left when it's in none."

`services.md`, `service-level-diagram.md`, `external-dependencies.md` and the component docs: no
change.
