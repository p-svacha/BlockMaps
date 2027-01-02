When a [[Node]] disappears, everything standing on it falls straight down to the next node below. For example when a crate is destroyed or an [[Air Node]] is removed.

- **Things** need enough space and the right ground there, like when placing them. Else they break.
- Things that stand on several nodes also break if only some of them disappear.
- **Characters** never break. If they can't stay where they land, they move to the closest free node.
- Who is moving gets stopped and falls from where they are. If only the node they were going to is gone, they stay on the one they came from.
- Landing counts as walking onto the node, so traps go off.
- [[Fence|Fences]], hedges and [[Ladder|ladders]] always break.
- What has fallen takes everything on top with it, so stacks fall together.

It happens immediately. The falling is only shown as a [[Flight]], to those who see it. Everyone else remembers things where they were ([[Actor Memory]]).

Code: `World.LetEntitiesFall()`, `Entity.FallTo()`, `Comp_Movement.Land()`
