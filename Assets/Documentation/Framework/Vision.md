Everything has one of three states for each [[Actor]]:

- **Visible**: seen right now.
- **Explored**: known, but not seen right now (fog of war).
- **Unexplored**: never seen, not drawn.

An [[Entity]] sends one ray to each [[Node]], entity and [[Wall Column]] in its vision range. What the ray hits becomes visible, and if it blocks vision the ray ends there. Nodes it can directly move to are always visible.

Some things get explored without being visible, because a ray hit something attached to them:
- nodes below a visible entity or [[Fence]]
- nodes on top of and in front of a visible [[Block Wall]]
- nodes seen from below, like a ceiling. Nothing standing on them is revealed.

For entities, each actor remembers where it last saw them. They are drawn darker there, and transparent if they can move. If a known entity disappears unseen, a **ghost marker** that looks the same stays until the actor looks there again.

The **visibility mode** of an entity decides how other actors can see it. Its own actor always sees it.
- **Normal**: when it is in their vision.
- **Invisible**: never. Drawn slightly transparent for its own actor if it can move.
- **Revealed**: always, no matter where it is.

Code: `Entity.SetVisibilityMode()`, `VisionCalculator` (what an entity sees), `Entity.UpdateVision()` (applies it)
