Everything has one of three states for each [[Actor]]:

- **Visible**: seen right now.
- **Explored**: known, but not seen right now (fog of war).
- **Unexplored**: never seen, not drawn.

The **vision mode** decides how entities see. The [[World]] has one, and each [[Entity]] can override it with its own.
- **Off**: everything is always visible for everyone, nothing is calculated or remembered. Only possible for the whole world.
- **SingleRay**: one ray to the center of each [[Node]], entity and [[Wall Column]] in vision range.
- **MultiRay** (default): if something was missed, the entity looks again. First it leans over the edges of its node, which also works around corners. Then it looks at other points, like the corners of a node, the head and feet of a character or the sides of a hedge. Walls right next to a visible tree or rock are visible too, also the ones that belong to the neighbouring node.
- **XRay**: everything in vision range is visible, also through walls.

A ray only decides about the one thing it is aimed at: it's visible if nothing in between blocks vision. Other things the ray passes or hits are not revealed. So what stands behind you never gives you away.

An entity is in range if one of its nodes is. Nodes an entity can directly move to are always visible. When the mode changes, everything explored stays explored.

[[Capture The Flag]] uses MultiRay. In the [[Block Editor]], the mode of the world can be changed in the Vision section, and the one of an entity in the Select & Move tool.

With rays, some things get explored without being visible, because they belong to something that is seen:
- nodes below a visible entity
- nodes on top of and in front of a visible [[Block Wall]], but not the one on top if a [[Wall]] stands on that edge (like the floor of a house)
- nodes seen from below, like a ceiling. Nothing standing on them is revealed.

[[Entity Node|Entity nodes]] are seen together with their entity.

For entities, each actor remembers where it last saw them ([[Actor Memory]]). They are drawn darker there, and transparent if they can move.

The **visibility mode** of an entity decides how other actors can see it. Its own actor always sees it.
- **Normal**: when it is in their vision.
- **Invisible**: only when it is in the vision of an entity that sees invisible things (`EntityDef.SeesInvisible`). Drawn slightly transparent if it can move.
- **Revealed**: always, no matter where it is.

A **vision preview** shows what an entity sees now, or would see from another node. Everything else that is known is drawn as fog of war. It's only drawn, nothing gets revealed or explored. It only uses what the [[Actor]] knows: unexplored things are ignored and don't block the view, and everything else blocks it where and in the [[Entity State|state]] it was last seen ([[Actor Memory]]). So it never gives anything away. Objects and characters look the same as without it. Try it in the Select & Move tool of the [[Block Editor]].

Code: `Entity.SetVisibilityMode()`, `VisionCalculator` (what an entity sees), `Entity.UpdateVision()` (applies it), `World.SetVisionMode()`, `Entity.SetVisionModeOverride()`, `World.ShowVisionPreview()`
