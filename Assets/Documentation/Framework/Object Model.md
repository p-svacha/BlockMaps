The model of any [[Entity]] or [[Wall]] on its own, no matter if it has its own GameObject or is part of a [[Chunk]] mesh. It is used for:

- **Highlight**: a yellow tint over something in the world, pulsing or weak and steady. It looks like what the [[Actor]] last saw and disappears when they notice that it's gone ([[Actor Memory]]).
- **Preview**: shows what would be placed, green if it's possible and red if not.
- **Shattering**: gets cut into pieces when the object is destroyed ([[Destruction]]).

Code: `ObjectModel.cs`, `World.SetHighlighted()`
