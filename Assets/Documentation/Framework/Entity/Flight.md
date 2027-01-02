---
aliases: [Flights, Arc]
---
An [[Entity]] flies through the air in an arc to where it is, like a thrown item. Only a visual effect: the entity already is at its target the whole time.

- Start, speed and height of the arc can be chosen. It can also grow on the way, like a camera that gets placed.
- It is only shown if you see both the [[Node]] where it starts and the one where it lands (see [[Vision]]). Else the entity is just there.
- [[Falling]] uses it too. It goes straight down, gets faster and is shown to everyone who saw the entity before.
- Hopping (see [[Transition]]) uses the same kind of arc, but there the entity really moves.

Code: `Arc.cs`, `Flight.cs`, `Entity.ShowFlight()`
