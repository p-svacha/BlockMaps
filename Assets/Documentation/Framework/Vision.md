Everything has one of three states for each [[Actor]]:

- **Visible**: seen right now.
- **Explored**: known, but not seen right now (fog of war).
- **Unexplored**: never seen, not drawn.

The **vision mode** decides how entities see. The [[World]] has one, and each [[Entity]] can override it with its own.
- **Off**: everything is always visible for everyone, nothing is calculated or remembered. Only possible for the whole world.
- **SingleRay**: one ray to each [[Node]], entity and [[Wall Column]] in vision range. What the ray hits becomes visible, and if it blocks vision the ray ends there.
- **MultiRay** (default): if something was missed, the entity looks again. First it leans over the edges of its node, which also works around corners. Then it looks at other points, like the corners of a node or the head and feet of a character. Walls right behind a visible tree or rock are visible too.
- **XRay**: everything in vision range is visible, also through walls.

Nodes an entity can directly move to are always visible. When the mode changes, everything explored stays explored.

[[Capture The Flag]] uses SingleRay. In the [[Block Editor]], the mode of the world can be changed in the Vision section, and the one of an entity in the Select & Move tool.

With rays, some things get explored without being visible, because a ray hit something attached to them:
- nodes below a visible entity or [[Fence]]
- nodes on top of and in front of a visible [[Block Wall]]
- nodes seen from below, like a ceiling. Nothing standing on them is revealed.

For entities, each actor remembers where it last saw them. They are drawn darker there, and transparent if they can move. If a known entity disappears unseen, a **ghost marker** that looks the same stays until the actor looks there again.

The **visibility mode** of an entity decides how other actors can see it. Its own actor always sees it.
- **Normal**: when it is in their vision.
- **Invisible**: never. Drawn slightly transparent for its own actor if it can move.
- **Revealed**: always, no matter where it is.

Code: `Entity.SetVisibilityMode()`, `VisionCalculator` (what an entity sees), `Entity.UpdateVision()` (applies it), `World.SetVisionMode()`, `Entity.SetVisionModeOverride()`
