Destroying removes an [[Entity]] or a [[Wall]] immediately and lets it shatter. Walls are usually destroyed as a whole [[Wall Column]].

- The [[Object Model]] is cut into pieces, which fly away from the hit, land on the ground and shrink away after about 2 seconds.
- The pieces are only visual and never block anything.
- Only who sees the object at that moment sees the pieces. Everyone else still remembers it until they see the place ([[Actor Memory]]).
- What stands on it falls down ([[Falling]]).
- Whoever is climbing over it right now finishes the move.

Terrain can't be destroyed.

Code: `World.DestroyObjects()`, `ShatterEffect.cs`, `ShatterPiece.cs`
