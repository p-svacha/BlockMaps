---
aliases: [Wall Columns]
---
A stack of [[Wall|walls]] directly above each other on the same side. For [[Vision]] it is one unit: seeing one wall reveals the whole column.

A new column starts:
- at a floor
- at a gap
- when see-through changes (wall to window)

Removed walls that someone still remembers ([[Actor Memory]]) each have their own column. They are noticed as gone together with the rest of their old column.

Columns are rebuilt automatically in each [[World Update]] and not saved. The vision state is stored in the walls.

Code: `WallColumn.cs`
