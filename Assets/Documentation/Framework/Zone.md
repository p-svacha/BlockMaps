A set of 2D [[Coordinates|coordinates]] over all altitudes, belonging to an [[Actor]]. Can give its actor permanent [[Vision]] inside and can be drawn with a border.

A zone can also forbid entities of its own actor: they can't be placed in it and can't move into it. If they were already inside when the zone was added, they can move in it until they leave.

Zones can be added and removed at any time, and who sees the border can change.

Example: the territories and flag zones in [[Capture The Flag]].

Code: `Zone.cs`, `World.AddZone()`, `World.RemoveZone()`, `World.SetZoneVisibility()`
