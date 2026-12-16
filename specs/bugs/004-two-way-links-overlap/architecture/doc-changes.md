# Architecture doc changes (bug 004)

## `docs/architecture/components/vizarchitect-app-desktop/components.md`

In the `LinkGeometry.cs` entry, replace "line ends (side by side for several links between the
same boxes)," with:

> line ends and label spots for several links between the same boxes, side by side whichever way
> each runs (`SideBySide`, giving a `SideBySideLine`: a line from the pair's second box to its
> first has its side offset flipped and its label share measured from the first box, so lines
> each way don't land on each other),

No other architecture doc changes: no new service, module, test suite, data store or integration.
