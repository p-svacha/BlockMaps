---
aliases: [Memory]
---
What an [[Actor]] remembers about things they don't see right now. It can be different from how the [[World]] really is.

For each known [[Entity]], it stores where and in which [[Entity State|state]] the actor last saw it. That's what gets drawn in the fog of war ([[Vision]]). It's only corrected when the actor sees the entity or its old place again, no matter if it was moved, changed or removed in the meantime.

What happens if the old place is seen and the entity isn't there anymore is set in its [[Def]] (`ExploredBehaviour`):
- **ForgetWhenGone** (default): it's forgotten.
- **KeepLastSeen**: still remembered there, for characters. Only forgotten if it doesn't exist anymore.
- **None**: never remembered at all.

A removed entity stays drawn until everyone who remembers it knows that it's gone. This also works for hedges, which are drawn together with their [[Chunk]].

[[Wall|Walls]] work the same way: a removed one stays drawn for everyone who explored it, until they see its place. Real [[Vision]] and movement go through it, but it still blocks the vision preview and can be hovered.

It also remembers the old [[Transition|transitions]] around everything that changed unseen (moved doors, placed or removed things) and how much entities like shrubs slowed down movement there, until the actor notices the change. That's why [[Pathfinding]] never gives away what the actor hasn't seen.

The [[Entity Node|nodes]] of an entity are remembered too. Paths can be planned over a crate that is already gone, until someone gets there and finds the way blocked. Once the actor knows that it's gone, everything they remembered on top is forgotten, only characters are then remembered on the node below.

The real [[Vision]] never uses the memory, only the vision preview does.

Code: `ActorMemory.cs`, `LastSeenInfo.cs`, `UnseenNavmeshChange.cs`, `Actor.Memory`, `Entity.GetLastSeenInfo()`
