---
aliases: [Memory]
---
What an [[Actor]] remembers about things they don't see right now. It can be different from how the [[World]] really is.

For each known [[Entity]], it stores where and in which [[Entity State|state]] the actor last saw it. That's what gets drawn in the fog of war ([[Vision]]). It's only corrected when the actor sees the entity or its old place again, no matter if it was moved, changed or removed in the meantime.

What happens if the old place is seen and the entity isn't there anymore is set in its [[Def]] (`ExploredBehaviour`):
- **ForgetWhenGone** (default): it's forgotten.
- **KeepLastSeen**: still remembered there, for characters. Only forgotten if it doesn't exist anymore.
- **None**: never remembered at all.

A removed entity stays drawn until everyone who remembers it knows that it's gone. Only hedges disappear right away, because they are drawn together with the [[Chunk]].

Code: `ActorMemory.cs`, `LastSeenInfo.cs`, `Actor.Memory`, `Entity.GetLastSeenInfo()`
