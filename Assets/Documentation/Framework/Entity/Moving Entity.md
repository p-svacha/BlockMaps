An [[Entity]] that can move, using the movement [[Component]]. Always 1x1 and max. 5 altitudes high.

Its attributes decide which [[Transition|transitions]] it can use and what they cost: speed, swimming, [[Climbing]] skill, max. hop height, max. [[Slope]], interaction skill (which [[Interactable|interactables]] it can use), how well it moves on each [[Surface]], and how much rough ground (slow surfaces, shrubs) slows it down.

Projects can calculate them in their own way, like [[Capture The Flag]] does with [[Skills]].

- `MoveTo(node)` finds a path and walks it. If something unknown is in the way, it takes another one.
- `MoveAlong(steps)` walks exactly the given steps. If something unknown is in the way, it stops in front of it.

Code: `MovingEntity.cs`, `Comp_Movement.cs`
