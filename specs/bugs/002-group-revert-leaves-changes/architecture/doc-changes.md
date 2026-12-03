# Architecture doc changes

No new service, module or test suite. One edit to an existing doc.

## `docs/architecture/modules/VizArchitect.Core.md`

**Planning** paragraph: the membership sentence becomes:

"A membership entry is one package name's group (null for none). It belongs only to the group the
package is in now: that group is modified, reverting it takes the entry back, and the change list
shows it there. A package in no group is listed under the system. The group a package left isn't
changed by it."

`services.md`, `service-level-diagram.md`, `external-dependencies.md` and the component docs: no
change.
